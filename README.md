<div align="center">

# PayIt

**An event-driven payment simulator**<br>
Angular · ASP.NET Core · Apache Kafka · Terraform

[![CI](https://github.com/clausevilla/payment-stream-system/actions/workflows/ci.yml/badge.svg)](https://github.com/clausevilla/payment-stream-system/actions/workflows/ci.yml)
![Angular](https://img.shields.io/badge/Angular-DD0031?logo=angular&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)
![Apache Kafka](https://img.shields.io/badge/Apache%20Kafka-231F20?logo=apachekafka&logoColor=white)
![Terraform](https://img.shields.io/badge/Terraform-844FBA?logo=terraform&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?logo=docker&logoColor=white)

</div>

## Contents

1. [Overview](#overview)
2. [How to run](#how-to-run)
3. [Architecture](#architecture)
   - [Payment Workflow](#payment-workflow)
   - [Frontend and backend](#frontend-and-backend)
   - [Event streaming with Kafka](#event-streaming-with-kafka)
   - [IaC with Terraform](#iac-with-terraform)
   - [Project structure](#project-structure)
4. [Quality and reliability](#quality-and-reliability)
5. [Next steps](#next-steps)

---

## Overview

PayIt simulates sending payments. You create a payment in the browser, the API saves it as `Pending` and publishes an event to Kafka, a separate worker processes it, and the result travels back through Kafka to update the status on screen without a page refresh.

**Tech Stack**

| | |
|---|---|
| **Frontend** | Angular, TypeScript, RxJS, signals, reactive forms |
| **Backend** | ASP.NET Core Web API and a .NET Worker Service (C#) |
| **Messaging** | Apache Kafka (KRaft mode, single broker), `Confluent.Kafka` client |
| **Infrastructure** | Terraform with the Docker and Kafka providers |
| **Quality** | xUnit, Angular unit tests, GitHub Actions CI, test-first bug fixes |

**Key Features**

- Two independent .NET services that communicate **only** through Kafka topics.
- A typed REST/JSON contract between the Angular UI and the API.
- Infrastructure (the broker *and* its topics) defined as code and reproducible with one command.
- **Failure handling:** rollback, a dead-letter topic, at-least-once delivery.
- **TDD:** Bugs reproduced with a failing test first, then fixed (visible as red and green commits).

--- 

## How to Run

**Prerequisites:** the .NET SDK, Node.js (LTS) with the Angular CLI (`npm install -g @angular/cli`), Docker Desktop, and Terraform.

1. **Start Kafka and create the topics**

   ```bash
   cd infra
   terraform init
   terraform apply
   ```

2. **Start the API** (in a new terminal)

   ```bash
   dotnet run --project src/Api
   ```

3. **Start the payment processor** (in a new terminal)

   ```bash
   dotnet run --project src/PaymentProcessor
   ```

4. **Start the frontend** (in a new terminal)

   ```bash
   cd src/web
   npm install
   ng serve
   ```

Open **http://localhost:4200**, send a payment, and watch it move from `Pending` to `Completed`. Try an amount over 50,000 to see a `Failed` result.

<details>
<summary><b>Troubleshooting</b></summary>

- **Payments stay `Pending`.** The payment processor is not running or cannot reach Kafka. Check that `docker ps` shows a `kafka` container.
- **Topics are missing, or Terraform cannot reach the broker on the first run.** Run `terraform apply -target=docker_container.kafka`, then `terraform apply`.

</details>


---

## Architecture

**[Diagram placeholder]** Should reflect:
The browser and the API are separate applications. The only connection between them is HTTP carrying JSON, and the browser never talks to Kafka.
The API and the worker are separate processes with no shared memory and no direct calls. Everything between them goes through Kafka.

### Payment Workflow 

```mermaid
sequenceDiagram
    autonumber
    participant UI as Angular UI
    participant API as ASP.NET Core API
    participant K as Kafka
    participant W as Payment processor
 
    Note over UI,API: Browser to API: HTTP and JSON only
    UI->>API: POST /api/payments
    API->>API: Validate and store payment as Pending
    API->>K: Publish PaymentCreated
    K-->>API: Acknowledged
    API-->>UI: 201 Created (Pending)
 
    Note over API,W: Service to service: Kafka topics only
    K->>W: Deliver PaymentCreated
    alt amount up to 50,000
        W->>K: Publish PaymentProcessed (Completed)
    else amount over 50,000
        W->>K: Publish PaymentProcessed (Failed)
    end
    W->>K: Commit offset
    K->>API: Deliver PaymentProcessed
    API->>API: Update stored status
 
    loop Every 2 seconds
        UI->>API: GET /api/payments
        API-->>UI: Payments with current status
    end
```

### Frontend and backend

| Method | Path | Purpose | Success response |
|---|---|---|---|
| `POST` | `/api/payments` | Create a payment | `201 Created` with the payment as `Pending` |
| `GET` | `/api/payments` | List all payments, newest first | `200 OK` |
| `GET` | `/api/payments/{id}` | Fetch one payment | `200 OK` or `404 Not Found` |
 
- `PaymentService` wraps Angular's `HttpClient`. The component subscribes to the returned Observable and stores the result in a signal that the template renders.
- The UI polls every 2 seconds and shows "Disconnected" with automatic retries if the API is unreachable. Polling is simple and robust, but updates can lag by up to two seconds.
- The API returns `400` for invalid input, allows CORS only from the Angular origin, and serializes enums as strings.

---

### Event streaming with Kafka

Kafka sits between the two services so the API never waits for processing. The API answers immediately, and events are stored on the broker: if the processor is stopped and restarted, Kafka still holds the events and nothing is lost.  
<!-- Add these below as a concise paragraph under this intro -->
- **Decoupling.** The API answers quickly and never waits for processing. The worker can be slow, restarted or replaced without the API noticing.
- **Durability.** Events are stored on the broker. If the worker is down, payments simply wait and are processed when it returns.
- **Independent scaling.** More worker instances can join the consumer group, and Kafka divides the partitions between them.
- **A natural audit trail.** The topics are an ordered record of what happened to each payment.

| Topic | Produced by | Consumed by | Purpose |
|---|---|---|---|
| `payments.created` | API | Payment processor | A new payment is waiting to be processed |
| `payments.processed` | Payment processor | API | The outcome (`Completed` or `Failed`) |
| `payments.created.dlq` | Payment processor | (inspection) | Dead-letter topic for malformed events |

**Event shapes**

```json
// payments.created   (key = payment id)
{
  "paymentId": "3f2c1b7e-5d0a-4c1e-9b7a-1f2e3d4c5b6a",
  "sender": "Alice",
  "receiver": "Bob",
  "amount": 250,
  "currency": "SEK",
  "createdAt": "2026-12-27T10:00:00Z"
}

// payments.processed   (key = payment id)
{
  "paymentId": "3f2c1b7e-5d0a-4c1e-9b7a-1f2e3d4c5b6a",
  "status": "Completed",
  "processedAt": "2026-12-27T10:00:02Z"
}
```

- **Key = payment id.** Events for the same payment always land in the same partition, so their order is preserved, and the topics are ready to scale to more partitions.
- **At-least-once.** Auto-commit is off. The worker commits its offset only after the result has been published, so a crash mid-processing means redelivery instead of loss. The cost is that processing must eventually become idempotent.
- **Dead-letter topic.** A malformed event is moved to `payments.created.dlq` and the worker carries on, so one bad message cannot block the pipeline.


### IaC with Terraform

Everything the app needs in order to run lives in [`infra/`](infra) and is created with `terraform apply`. Terraform state is stored locally and nothing is deployed to a cloud.
<!-- "This allows.... benefits: reproducible, indepotent, reviewable..." -->

| Resource | Provider | What it does |
|---|---|---|
| `docker_image` | `kreuzwerker/docker` | Pulls a **pinned** Kafka image (`apache/kafka:3.9.0`) |
| `docker_container` | `kreuzwerker/docker` | Runs the broker with its listener configuration and a health check |
| `kafka_topic` (one per topic) | `Mongey/kafka` | Creates the topics, using `for_each` over a list |

```bash
cd infra
terraform init     # download providers
terraform plan     # preview the changes, touch nothing
terraform apply    # create the broker and topics
terraform destroy  # tear it all down
```

> The broker has no persistent volume, so recreating the container also deletes the topics and their events. Run `terraform apply` again to recreate the topics.

### Project Structure
 
```text
payment-stream-system/
├── src/
│   ├── Api/                    ASP.NET Core API: controller, store, Kafka producer and result consumer
│   ├── PaymentProcessor/       .NET Worker Service: consumes, applies rules, publishes results
│   └── web/                    Angular frontend
├── tests/
│   ├── Api.Tests/              xUnit tests for the API
│   └── PaymentProcessor.Tests/ xUnit tests for the worker's rules and parsing
├── infra/                      Terraform: Kafka broker (Docker) and topics
├── docs/images/                Diagrams and screenshots used in this README
└── .github/workflows/ci.yml    CI pipeline
```
 
---

## Quality and reliability
 
### Failure handling
 
| Situation | What happens |
|---|---|
| Kafka is unreachable when a payment is created | The publish fails fast (5 s timeout), the API removes the payment and returns `503`, so nothing is left stuck as `Pending` |
| The worker is stopped | Events accumulate in `payments.created` and are processed from the last committed offset when it restarts |
| The worker crashes mid-processing | The offset was not committed, so the event is delivered again (at-least-once) |
| A malformed event arrives | The parser rejects it, it goes to `payments.created.dlq`, and the worker keeps running |
| The API cannot be reached from the UI | The status pill shows "Disconnected" and the UI retries every 2 seconds |

### Testing and CI
 
> **Bug fixes were written test-first.** Two real bugs, an orphaned `Pending` payment when publishing failed and a worker crash on malformed events, were first reproduced with a failing test (red commit) and then fixed (green commit). The pull request history shows the failing and passing checks.
 
| Layer | Tooling | Covers | Status |
|---|---|---|---|
| Backend unit | xUnit | `PaymentStore`, the controller (with a fake publisher), the amount rule, the event parser | Done |
| Frontend unit | Angular test runner | HTTP contract of `PaymentService`, app smoke test | Done |
| Integration | Testcontainers, real Kafka | Producer to topic to consumer | Next |
| End to end | Playwright | Create a payment in the browser and watch it complete | Next |
 
The controller depends on an `IPaymentEventPublisher` interface, so tests run without a broker by passing in a fake.
 
GitHub Actions runs on every pull request and on `main`: **backend** (build and test), **frontend** (install, build, test) and **terraform** (`fmt -check` and `validate`).
 
```bash
dotnet test                                  # backend
cd src/web && npm test -- --watch=false      # frontend
cd infra && terraform fmt -check && terraform validate
```
 
### Security
 
- Requests are validated server-side (required fields, amount range, three-letter currency).
- CORS is restricted to the frontend origin.
- The Kafka broker is bound to `127.0.0.1` so it is not reachable from other machines.
- Untrusted event payloads are parsed defensively and bad ones are dead-lettered.
 
---
 
## Next steps
 
PayIt is scoped as a simulator. These are the next steps, in priority order, and the gap each one closes:
 
- **PostgreSQL with the transactional outbox pattern.** Payments survive restarts, and a crash between saving a payment and publishing its event can no longer lose it.
- **Idempotent processing and an `Idempotency-Key` header on `POST`.** Safe under at-least-once redelivery and client retries.
- **Integration and end-to-end tests** (Testcontainers, Playwright). Verify the real Kafka path and the full browser flow.
- **Authentication, rate limiting and Kafka TLS/SASL.** Hardening beyond input validation.
- **SignalR instead of polling.** Status changes pushed to the browser as they happen.
 
---


<div align="center">

Built by Claudia Sevilla Eslava · [@clausevilla](https://github.com/clausevilla)

</div>