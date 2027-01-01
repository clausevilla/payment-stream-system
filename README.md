# PayIt: Event-driven payment simulator

[![CI](https://github.com/clausevilla/payment-stream-system/actions/workflows/ci.yml/badge.svg)](https://github.com/clausevilla/payment-stream-system/actions/workflows/ci.yml)&nbsp;&nbsp;
![Angular](https://img.shields.io/badge/Angular-DD0031?logo=angular&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)
![Apache Kafka](https://img.shields.io/badge/Apache%20Kafka-231F20?logo=apachekafka&logoColor=white)
![Terraform](https://img.shields.io/badge/Terraform-844FBA?logo=terraform&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?logo=docker&logoColor=white)

## Overview

<div align="justify">

PayIt simulates sending payments. When a payment is created in the browser, the API saves it as `Pending` and publishes an event to Kafka, a separate worker processes it, and the result travels back through Kafka to update the status on screen without a page refresh.

**Tech Stack:** Angular (TypeScript), ASP.NET Core and .NET Worker Service (C#), Apache Kafka, Terraform, Docker.

</div>

### Highlights

- **Event-driven:** two independent .NET services that communicate only through Kafka.
- **Failure handling:** rollback, dead-letter topic, and at-least-once delivery.
- **Infrastructure as Code:** the Kafka broker and topics are created with Terraform.
- **Quality:** xUnit and Angular tests, GitHub Actions CI, and test-first bug fixes (TDD).


## Architecture

![PayIt payment flow: Angular frontend, ASP.NET Core API, Kafka topics and payment processor](docs/payment-system.drawio.png)

### Frontend to API
Angular's `HttpClient` calls the ASP.NET Core API over REST/JSON. CORS middleware allows browser access from the Angular origin only, and the UI polls every 2 seconds for status updates.

### Event streaming with Kafka
The API never waits for processing: it publishes an event and responds immediately, while a separate worker does the work.

| Topic | Flow | Purpose |
|---|---|---|
| `payments.created` | API → worker | A payment is waiting to be processed |
| `payments.processed` | Worker → API | The outcome: `Completed` or `Failed` |
| `payments.created.dlq` | Worker → inspection | Malformed events |

- **Decoupled:** if the worker is down, events wait in Kafka until it returns.
- **Ordered:** events are keyed by payment id, preserving per-payment order within a topic.
- **Reliable:** offsets are committed only after the result is published (at-least-once delivery).

### Infrastructure as Code with Terraform
<div align="justify">

One `terraform apply` creates a pinned Kafka broker in Docker and all its topics. The setup is reproducible, version-controlled and reviewable like any other code, and `terraform plan` previews changes before they happen.

</div>


## Failure Handling
 
| Situation | Action |
|---|---|
| Kafka is unreachable when a payment is created | The API removes the payment and returns `503`, so nothing is stuck as `Pending` |
| The worker is stopped | Events accumulate in `payments.created` and are processed when it restarts |
| The worker crashes mid-processing | The offset is not yet committed, so the event is delivered again (at-least-once) |
| An event is malformed | It goes to a dead-letter topic and the worker keeps running |


## Testing and CI

<div align="justify">
Two real bugs (a payment left `Pending` after a failed publish, and a worker crash on malformed events) were first reproduced with a failing test, then fixed (Red-Green-Refactor). CI builds and tests the backend and frontend, and validates the Terraform on every pull request and on `main`.

</div>

```bash
dotnet test                                  # backend
cd src/web && npm test -- --watch=false      # frontend
cd infra && terraform fmt -check && terraform validate
```
> The controller depends on an `IPaymentEventPublisher` interface, so tests run without a broker by passing in a fake.

**Security basics:** server-side validation, restricted CORS and a Kafka broker bound to localhost.

 
## Next steps
 
- PostgreSQL with a transactional outbox, so payments survive restarts and events are not lost.
- Idempotent processing, so redelivered events and client retries are safe.
- Integration and end-to-end tests (Testcontainers, Playwright).
- Authentication, Kafka TLS/SASL and SignalR instead of polling.


## How to Run

Requires the .NET SDK, Node.js (LTS) with the Angular CLI, Docker Desktop and Terraform.
 
```bash
cd infra && terraform init && terraform apply     # Kafka and topics
dotnet run --project src/Api                      # new terminal, from the repo root
dotnet run --project src/PaymentProcessor         # new terminal, from the repo root
cd src/web && npm install && ng serve             # new terminal, from the repo root
```
 
Open http://localhost:4200 and send a payment. An amount over 50,000 gives a `Failed` result.


## Project Structure
 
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
Built by **Claudia Sevilla Eslava**, Software Engineering graduate from Chalmers and the University of Gothenburg. [LinkedIn](https://www.linkedin.com/in/csev/).