terraform {
  required_providers {
    docker = {
      source  = "kreuzwerker/docker" # pulls kafka image and runs the container
      version = "~> 3.0"
    }
    kafka = {
      source  = "Mongey/kafka" # connects to localhost:9092 to create/manage kafka topics
      version = "~> 0.8"
    }
  }
}

# --- Providers -------------------------------------------------------------

provider "docker" {}

provider "kafka" {
  bootstrap_servers = ["localhost:9092"]
  tls_enabled       = false # the provider defaults to TLS; our local broker is plaintext
}

# --- Variables and locals --------------------------------------------------

variable "kafka_version" {
  type    = string
  default = "3.9.0"
}

locals {
  topics = ["payments.created", "payments.processed", "payments.created.dlq"]
}

# --- Kafka broker (Docker) -------------------------------------------------

resource "docker_image" "kafka" {
  name         = "apache/kafka:${var.kafka_version}"
  keep_locally = true
}

# Starts Kafka Docker container and waits for its healthcheck
resource "docker_container" "kafka" {
  name  = "kafka"
  image = docker_image.kafka.image_id

  ports {
    internal = 9092
    external = 9092
    ip       = "127.0.0.1" # bind broker to localhost
  }

  env = [
    "KAFKA_NODE_ID=1",
    "KAFKA_PROCESS_ROLES=broker,controller",
    "KAFKA_LISTENERS=PLAINTEXT://:9092,CONTROLLER://:9093",
    "KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://localhost:9092",
    "KAFKA_CONTROLLER_LISTENER_NAMES=CONTROLLER",
    "KAFKA_LISTENER_SECURITY_PROTOCOL_MAP=CONTROLLER:PLAINTEXT,PLAINTEXT:PLAINTEXT",
    "KAFKA_CONTROLLER_QUORUM_VOTERS=1@localhost:9093",
    "KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR=1",
    "KAFKA_TRANSACTION_STATE_LOG_REPLICATION_FACTOR=1",
    "KAFKA_TRANSACTION_STATE_LOG_MIN_ISR=1",
    "KAFKA_GROUP_INITIAL_REBALANCE_DELAY_MS=0",
  ]

  # Terraform waits until this check passes, so topics aren't created
  # before the broker is ready to accept connections.
  healthcheck {
    test         = ["CMD-SHELL", "/opt/kafka/bin/kafka-broker-api-versions.sh --bootstrap-server localhost:9092 > /dev/null 2>&1"]
    interval     = "5s"
    timeout      = "10s"
    retries      = 12
    start_period = "10s"
  }

  wait         = true
  wait_timeout = 120
}

# --- Topics ----------------------------------------------------------------
# Creates payments.created and payments.processed topics before the app runs.

resource "kafka_topic" "payments" {
  for_each = toset(local.topics)

  name               = each.value
  partitions         = 1
  replication_factor = 1

  depends_on = [docker_container.kafka]
}