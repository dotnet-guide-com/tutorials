# dotnet-guide.com - Tutorial Code Samples

Runnable .NET code samples that accompany tutorials published on
[dotnet-guide.com](https://www.dotnet-guide.com/).

Each sample folder contains a focused implementation of one tutorial topic. The full explanation, design reasoning, production considerations, and step-by-step walkthrough remain on the corresponding DOTNET GUIDE tutorial page.

## Available samples

| Sample | What it demonstrates | Full tutorial |
| --- | --- | --- |
| [`dotnet-ai/provider-agnostic-chat-gateway`](dotnet-ai/provider-agnostic-chat-gateway/) | .NET 10 `Microsoft.Extensions.AI` gateway with allow-listed `IChatClient` providers, bounded conversation state, SSE streaming, safe function calling, and deterministic tests | [Microsoft.Extensions.AI Tutorial: Build a Multi-Provider IChatClient Gateway](https://www.dotnet-guide.com/tutorials/dotnet-ai/provider-agnostic-chat-gateway/) |
| [`dotnet-ai/hybrid-search-ef-core-pgvector`](dotnet-ai/hybrid-search-ef-core-pgvector/) | Verified .NET 10 API combining PostgreSQL full-text search (GIN) and pgvector cosine retrieval (HNSW), fused with Reciprocal Rank Fusion | [Hybrid Search in .NET with EF Core 10 and pgvector](https://www.dotnet-guide.com/tutorials/dotnet-ai/hybrid-search-ef-core-pgvector/) |
| [`dotnet-ai/agent-framework-incident-triage`](dotnet-ai/agent-framework-incident-triage/) | Evidence-first Microsoft Agent Framework sample with read-only tools, deterministic incident evidence, `AgentSession` reuse, and correlation-vs-causation boundaries | [Microsoft Agent Framework Tutorial in C#: Build a Tool-Using AI Agent](https://www.dotnet-guide.com/tutorials/dotnet-ai/agent-framework-incident-triage/) |
| [`dotnet-ai/mcp-server-csharp-dotnet`](dotnet-ai/mcp-server-csharp-dotnet/) | .NET 10 MCP stdio server with three read-only tools, deterministic JSON-backed data, real client discovery/invocation, protocol error verification, and deterministic tests | [Build Your First MCP Server in C# and .NET](https://www.dotnet-guide.com/tutorials/dotnet-ai/mcp-server-csharp-dotnet/) |
| [`dotnet-ai/microsoft-extensions-ai-evaluation`](dotnet-ai/microsoft-extensions-ai-evaluation/) | Offline prompt regression testing across 12 incidents and five hard checks, with optional live evaluation | Tutorial in preparation. [Browse .NET AI tutorials](https://www.dotnet-guide.com/tutorials/dotnet-ai/) |
| [`dotnet-ai/opentelemetry-ai-observability`](dotnet-ai/opentelemetry-ai-observability/) | .NET 10 traces and metrics for model calls, tool execution, and a downstream Evidence API, with deterministic tests and optional Jaeger and live-model runs | Tutorial in preparation. [Browse .NET AI tutorials](https://www.dotnet-guide.com/tutorials/dotnet-ai/) |
| [`dotnet-aspire/orchestrate-distributed-system`](dotnet-aspire/orchestrate-distributed-system/) | Minimal Aspire AppHost coordinating a web project and API with service discovery and startup ordering | [Aspire in .NET: Orchestrate, Run, and Deploy a Distributed System from One App Host](https://www.dotnet-guide.com/tutorials/dotnet-aspire/orchestrate-distributed-system/) |
| [`software-architecture/architecture-testing-dotnet`](software-architecture/architecture-testing-dotnet/) | Minimal NetArchTest.eNhancedEdition rule that prevents Domain from depending on outer layers | [Architecture Testing in .NET: Enforce Layer and Module Boundaries with NetArchTest and ArchUnitNET](https://www.dotnet-guide.com/tutorials/software-architecture/architecture-testing-dotnet/) |
| [`distributed-systems/transactional-outbox-ef-core`](distributed-systems/transactional-outbox-ef-core/) | Minimal EF Core and SQLite demonstration that saves business state and an outbox message atomically, then publishes it through a one-shot relay | [Transactional Outbox Pattern in .NET with EF Core (.NET 10): Fix the Dual-Write Problem](https://www.dotnet-guide.com/tutorials/distributed-systems/transactional-outbox-ef-core/) |
| [`aspnet-core/api-security-in-practice`](aspnet-core/api-security-in-practice/) | Minimal JWT bearer authentication, note ownership enforcement, and rate limiting for an ASP.NET Core API | [ASP.NET Core 8 API Security: JWT Authentication, CSRF Protection & Rate Limiting](https://www.dotnet-guide.com/tutorials/aspnet-core/api-security-in-practice/) |
| [`aspnet-core/passkey-first-identity`](aspnet-core/passkey-first-identity/) | Minimal .NET 10 Identity sample for passkey enrollment, username-first passkey sign-in, antiforgery protection, and stored credential listing | [Passkeys in ASP.NET Core Identity (.NET 10): Build a Passwordless-First Web App with WebAuthn](https://www.dotnet-guide.com/tutorials/aspnet-core/passkey-first-identity/) |
| [`aspnet-core/build-web-api-dotnet-8`](aspnet-core/build-web-api-dotnet-8/) | Minimal .NET 10 Todo API demonstrating route groups, dependency injection, CRUD status codes, validation, middleware, and integration testing | [ASP.NET Core Fundamentals: Build Web APIs on .NET 8](https://www.dotnet-guide.com/tutorials/aspnet-core/build-web-api-dotnet-8/) |
| [`aspnet-core/caching-outputcache-redis-invalidation`](aspnet-core/caching-outputcache-redis-invalidation/) | Minimal .NET 10 Catalog API demonstrating Output Cache policies, query and route variation, tag eviction, write-path invalidation, and integration testing | [ASP.NET Core Caching: Output Cache, Redis & Invalidation Strategies That Actually Work](https://www.dotnet-guide.com/tutorials/aspnet-core/caching-outputcache-redis-invalidation/) |
| [`aspnet-core/minimal-apis-real-world`](aspnet-core/minimal-apis-real-world/) | Focused .NET 10 Orders API demonstrating endpoint filters, FluentValidation, URL-segment versioning, typed results, and partitioned rate limiting | [ASP.NET Core / Minimal APIs in the Real World: Filters, Validation, Versioning & Rate Limiting](https://www.dotnet-guide.com/tutorials/aspnet-core/minimal-apis-real-world/) |
| [`blazor/create-interactive-ui-csharp-12`](blazor/create-interactive-ui-csharp-12/) | Interactive .NET 10 Todo Dashboard demonstrating Razor components, form binding, DataAnnotations validation, scoped state, EventCallback communication, filtering, and bUnit component tests | [Blazor Web Development: Create Interactive UIs with C# 12](https://www.dotnet-guide.com/tutorials/blazor/create-interactive-ui-csharp-12/) |
| [`blazor/forms-validation-masterclass`](blazor/forms-validation-masterclass/) | Focused .NET 10 Profile Settings form demonstrating manual EditContext management, DataAnnotations, FluentValidation, backend field-error mapping, accessible inputs, dirty state, and bUnit testing | [Blazor .NET 8 Forms & Validation: EditForm, FluentValidation & Server Error Handling](https://www.dotnet-guide.com/tutorials/blazor/forms-validation-masterclass/) |
| [`blazor/ssr-interactive-islands`](blazor/ssr-interactive-islands/) | Focused .NET 10 catalog demonstrating static SSR, streaming review updates, a serializable render-mode boundary, an Interactive Server cart island, and component/integration testing | [Blazor SSR & Interactive Islands: Streaming Rendering, Auto Render Mode & Progressive Enhancement](https://www.dotnet-guide.com/tutorials/blazor/ssr-interactive-islands/) |
| [`cloud-native/dockerize-aspnet-core-clean-images`](cloud-native/dockerize-aspnet-core-clean-images/) | Focused .NET 10 container sample demonstrating a multi-stage Dockerfile, locked restore, runtime-only image, non-root execution, port 8080, runtime configuration, health checks, hardened Compose settings, and CI smoke testing | [Dockerizing ASP.NET Core: Multi-Stage Builds, Clean Images & a Production-Ready Ship Workflow](https://www.dotnet-guide.com/tutorials/cloud-native/dockerize-aspnet-core-clean-images/) |
| [`cloud-native/health-resilience-zero-downtime`](cloud-native/health-resilience-zero-downtime/) | Focused .NET 10 Orders API demonstrating tagged liveness/readiness checks, structured health output, shutdown readiness draining, typed HttpClient retries, circuit breaking, attempt timeouts, and deterministic integration testing | [.NET 8 Cloud-Native: Health Probes, Polly Resilience & Zero-Downtime Kubernetes Deployments](https://www.dotnet-guide.com/tutorials/cloud-native/health-resilience-zero-downtime/) |
| [`cloud-native/polly-resilience`](cloud-native/polly-resilience/) | Focused .NET 10 Polly v8 catalog sample demonstrating explicit stale-cache fallback, timeout-driven degradation, outbound concurrency isolation, strategy event counters, and deterministic integration testing | [Polly Resilience (Polly v8): Timeouts, Retries, Circuits, Bulkheads, Hedging](https://www.dotnet-guide.com/tutorials/cloud-native/polly-resilience/) |
| [`csharp-language/csharp-12-features`](csharp-language/csharp-12-features/) | Focused .NET 10 console lab locked to C# 12.0, demonstrating primary constructors with explicit properties, collection expressions and spreads, default lambda parameters, tuple-type aliases, deterministic output, and unit tests | [C# 12 Language Features: Primary Constructors, Collections & More](https://www.dotnet-guide.com/tutorials/csharp-language/csharp-12-features/) |
| [`csharp-language/high-performance-memory-management`](csharp-language/high-performance-memory-management/) | Focused .NET 10 UTF-8 ingestion sample demonstrating PipeReader framing, segmented ReadOnlySequence handling, span-based numeric parsing, bounded MemoryPool ownership, strict input validation, deterministic output, and tests | [High-Performance C#: Span<T>, Memory<T>, SIMD & Pipelines](https://www.dotnet-guide.com/tutorials/csharp-language/high-performance-memory-management/) |
| [`csharp-language/modern-patterns-result-pipeline`](csharp-language/modern-patterns-result-pipeline/) | Focused .NET 10 console companion locked to C# 12.0, demonstrating a custom Result type, safe and diagnostic errors, Map/Bind/BindAsync composition, invariant text-import validation, short-circuit persistence, cancellation, deterministic output, and tests | [C# 12 Functional Patterns: Result Type, Error Handling & Composable Pipeline Testing](https://www.dotnet-guide.com/tutorials/csharp-language/modern-patterns-result-pipeline/) |
| [`dotnet-8-essentials/background-jobs-hostedservice-queues`](dotnet-8-essentials/background-jobs-hostedservice-queues/) | Focused ASP.NET Core Minimal API demonstrating a bounded Channel queue, asynchronous backpressure, a BackgroundService consumer, fresh scoped handlers, safe in-memory job status, exception isolation, cancellation, and integration tests | [.NET 8 Background Jobs: IBackgroundTaskQueue, BackgroundService & Production-Ready Patterns](https://www.dotnet-guide.com/tutorials/dotnet-8-essentials/background-jobs-hostedservice-queues/) |
| [`dotnet-8-essentials/configuration-secrets-environments`](dotnet-8-essentials/configuration-secrets-environments/) | Focused .NET 10 Minimal API demonstrating layered configuration precedence, prefixed environment variables, command-line overrides, strongly typed options, startup validation, User Secrets metadata, a lightweight feature flag, and safe Development-only diagnostics | [.NET 8 Configuration & Secrets Management: Typed Options, User Secrets & Feature Flags](https://www.dotnet-guide.com/tutorials/dotnet-8-essentials/configuration-secrets-environments/) |
| [`dotnet-8-essentials/core-features-get-started`](dotnet-8-essentials/core-features-get-started/) | Focused .NET 10 Native AOT Minimal API demonstrating CreateSlimBuilder, source-generated JSON, typed DI, AOT-safe endpoints, analyzer-aware publishing, and direct native-binary smoke testing | [.NET 8 Essentials: Core Features & Getting Started](https://www.dotnet-guide.com/tutorials/dotnet-8-essentials/core-features-get-started/) |
| [`dotnet-8-essentials/observability-opentelemetry`](dotnet-8-essentials/observability-opentelemetry/) | Focused .NET 10 OpenTelemetry companion demonstrating ASP.NET Core request instrumentation, custom ActivitySource spans, low-cardinality Meter metrics, structured ILogger events, automatic log-to-trace correlation, console export, and deterministic tests without external observability infrastructure | [.NET 8 Observability with OpenTelemetry: Tracing, Metrics & Structured Logging](https://www.dotnet-guide.com/tutorials/dotnet-8-essentials/observability-opentelemetry/) |
| [`ef-core/advanced-modeling-performance`](ef-core/advanced-modeling-performance/) | Focused .NET 10 / EF Core 10 relational-data companion demonstrating DTO projection, no-tracking reads, a compiled hot-path query, named soft-delete filtering, ExecuteUpdate, ExecuteDelete, and explicit change-tracker caveats with deterministic SQLite tests | [EF Core Advanced Modeling & Performance: Owned Types, Converters, JSON/Temporal Tables, Compiled Queries](https://www.dotnet-guide.com/tutorials/ef-core/advanced-modeling-performance/) |
| [`ef-core/modern-data-access-dotnet`](ef-core/modern-data-access-dotnet/) | Focused .NET 10 / EF Core 10 relationship-loading companion demonstrating one-to-many and many-to-many modeling, an intentional N+1 baseline, eager and filtered Include, split-query loading, explicit loading, SELECT-command counting, and deterministic SQLite verification | [EF Core 8 Fundamentals: Modern Data Access with .NET 8](https://www.dotnet-guide.com/tutorials/ef-core/modern-data-access-dotnet/) |
| [`ef-core/multitenancy-softdelete-auditing`](ef-core/multitenancy-softdelete-auditing/) | Focused .NET 10 / EF Core 10 multi-tenant data guardrail companion demonstrating fail-closed tenant filtering, named soft-delete filtering, tenant-scoped composite identity, SaveChanges interception, automatic audit metadata, selective deleted-record access, cross-tenant mutation rejection, and deterministic SQLite isolation tests | [EF Core 8 Multi-Tenancy: Tenant Isolation, Soft Deletes, Audit Trails & Query Filters](https://www.dotnet-guide.com/tutorials/ef-core/multitenancy-softdelete-auditing/) |
| [`ef-core/testing-sqlite-inmemory-vs-inmemory`](ef-core/testing-sqlite-inmemory-vs-inmemory/) | Focused .NET 10 / EF Core 10 provider-contrast companion demonstrating how SQLite in-memory and the EF Core InMemory provider differ on unique constraints, foreign keys, transactions, and database-side cascades while explicitly treating SQLite as a test double rather than production-provider parity | [EF Core Testing: SQLite In-Memory vs InMemory Provider — Which One Can You Actually Trust?](https://www.dotnet-guide.com/tutorials/ef-core/testing-sqlite-inmemory-vs-inmemory/) |

## Companion articles
- [Common Microsoft.Extensions.AI mistakes](https://www.dotnet-guide.com/articles/dotnet-ai/microsoft-extensions-ai-common-mistakes/)
- [Vector search in .NET: Common mistakes](https://www.dotnet-guide.com/articles/dotnet-ai/vector-search-common-mistakes/)
- [NetArchTest, ArchUnitNET, and Roslyn analyzers](https://www.dotnet-guide.com/articles/software-architecture/netarchtest-archunitnet-roslyn-analyzers/)
- [Transactional outbox relay: Common mistakes](https://www.dotnet-guide.com/articles/distributed-systems/outbox-relay-common-mistakes/)
- [ASP.NET Core API security checklist](https://www.dotnet-guide.com/articles/aspnet-core-api-security-checklist/)

## Download and run

1. Click the green **Code** button.
2. Choose **Download ZIP**.
3. Extract the downloaded archive.
4. Open PowerShell in the required sample folder.
5. Follow that folder's `README.md`.

### Provider-agnostic chat gateway

```powershell
cd dotnet-ai\provider-agnostic-chat-gateway
dotnet restore ProviderAgnosticChatGateway.slnx
dotnet test ProviderAgnosticChatGateway.slnx --configuration Release
dotnet run --project .\src\ProviderAgnosticChatGateway\ProviderAgnosticChatGateway.csproj
```

### Hybrid search with EF Core and pgvector

```powershell
cd dotnet-ai\hybrid-search-ef-core-pgvector
dotnet restore .\HybridSearch.slnx
dotnet build .\HybridSearch.slnx --configuration Release --no-restore
dotnet test .\HybridSearch.slnx --configuration Release --no-build
```

For the live PostgreSQL + pgvector + Ollama verification path, follow this sample folder's `README.md` and run `.\scripts\verify.ps1`.

### Agent Framework incident triage

```powershell
cd dotnet-ai\agent-framework-incident-triage
dotnet restore
dotnet test
```

### First MCP server in C# and .NET

```powershell
cd dotnet-ai\mcp-server-csharp-dotnet
dotnet restore .\FirstMcpServer.slnx
dotnet build .\FirstMcpServer.slnx --configuration Release --no-restore
dotnet test .\tests\FirstMcpServer.Tests\FirstMcpServer.Tests.csproj --configuration Release --no-build
dotnet run --project .\src\McpClientDemo\McpClientDemo.csproj --configuration Release --no-build -- .\src\FirstMcpServer\bin\Release\net10.0\FirstMcpServer.dll
```
### Microsoft.Extensions.AI.Evaluation incident triage

```powershell
cd dotnet-ai\microsoft-extensions-ai-evaluation
dotnet test .\MicrosoftExtensionsAIEvaluation.slnx --configuration Release
dotnet run --project .\src\EvaluationRunner --configuration Release -- .
dotnet run --project .\src\EvaluationRunner --configuration Release -- --repaired .
```

## Repository structure

```text
tutorials/
|-- dotnet-ai/
|   |-- provider-agnostic-chat-gateway/
|   |   |-- ProviderAgnosticChatGateway.slnx
|   |   |-- README.md
|   |   |-- global.json
|   |   |-- verified-environment.json
|   |   |-- docs/
|   |   |-- src/
|   |   `-- tests/
|   |-- hybrid-search-ef-core-pgvector/
|   |   |-- HybridSearch.slnx
|   |   |-- docker-compose.yml
|   |   |-- README.md
|   |   |-- src/HybridSearch.Api/
|   |   |-- tests/HybridSearch.Api.Tests/
|   |   `-- scripts/verify.ps1
|   |-- agent-framework-incident-triage/
|   |   |-- AgentFrameworkIncidentTriage.slnx
|   |   |-- README.md
|   |   |-- global.json
|   |   |-- verified-environment.json
|   |   |-- docs/
|   |   |-- src/
|   |   `-- tests/
|   |-- mcp-server-csharp-dotnet/
|   |   |-- FirstMcpServer.slnx
|   |   |-- README.md
|   |   |-- global.json
|   |   |-- verified-environment.json
|   |   |-- docs/
|   |   |-- scripts/
|   |   |-- src/
|   |   `-- tests/
|   `-- microsoft-extensions-ai-evaluation/
|       |-- MicrosoftExtensionsAIEvaluation.slnx
|       |-- cases/
|       |-- prompts/
|       |-- responses/
|       |-- reports/
|       |-- src/
|       `-- tests/
|-- dotnet-aspire/
|   `-- orchestrate-distributed-system/
|       |-- AspireOrchestrationMinimal.slnx
|       |-- README.md
|       |-- AspireOrchestrationMinimal.AppHost/
|       |   |-- AppHost.cs
|       |   `-- AspireOrchestrationMinimal.AppHost.csproj
|       |-- AspireOrchestrationMinimal.Api/
|       |   |-- Program.cs
|       |   `-- AspireOrchestrationMinimal.Api.csproj
|       `-- AspireOrchestrationMinimal.Web/
|           |-- Program.cs
|           `-- AspireOrchestrationMinimal.Web.csproj
|-- software-architecture/
|   `-- architecture-testing-dotnet/
|       |-- ArchitectureGuardMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   |-- ArchitectureGuard.Domain/
|       |   |   |-- ArchitectureGuard.Domain.csproj
|       |   |   |-- DomainAssemblyMarker.cs
|       |   |   `-- Order.cs
|       |   |-- ArchitectureGuard.Application/
|       |   |   |-- ArchitectureGuard.Application.csproj
|       |   |   |-- ApplicationAssemblyMarker.cs
|       |   |   `-- GetOrderSummary.cs
|       |   `-- ArchitectureGuard.Infrastructure/
|       |       |-- ArchitectureGuard.Infrastructure.csproj
|       |       |-- InfrastructureAssemblyMarker.cs
|       |       `-- InMemoryOrderRepository.cs
|       `-- tests/
|           `-- ArchitectureGuard.ArchitectureTests/
|               |-- ArchitectureGuard.ArchitectureTests.csproj
|               `-- LayerRules.cs
|-- distributed-systems/
|   `-- transactional-outbox-ef-core/
|       |-- TransactionalOutboxMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   `-- TransactionalOutboxMinimal/
|       |       |-- TransactionalOutboxMinimal.csproj
|       |       |-- Program.cs
|       |       |-- Data/
|       |       |   `-- OrdersDbContext.cs
|       |       |-- Domain/
|       |       |   `-- Order.cs
|       |       |-- Messaging/
|       |       |   |-- OrderPlaced.cs
|       |       |   |-- OutboxMessage.cs
|       |       |   |-- IPublisher.cs
|       |       |   |-- InMemoryPublisher.cs
|       |       |   `-- OutboxRelay.cs
|       |       `-- Services/
|       |           `-- OrderService.cs
|       `-- tests/
|           `-- TransactionalOutboxMinimal.Tests/
|               |-- TransactionalOutboxMinimal.Tests.csproj
|               `-- OutboxFlowTests.cs
|-- dotnet-8-essentials/
|   |-- background-jobs-hostedservice-queues/
|   |   |-- BackgroundJobQueueMinimal.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- BackgroundJobQueueMinimal/
|   |   |       |-- BackgroundJobQueueMinimal.csproj
|   |   |       |-- Program.cs
|   |   |       |-- Jobs/
|   |   |       |   |-- BackgroundJobModels.cs
|   |   |       |   |-- IBackgroundJobQueue.cs
|   |   |       |   |-- BoundedBackgroundJobQueue.cs
|   |   |       |   |-- IJobTracker.cs
|   |   |       |   |-- InMemoryJobTracker.cs
|   |   |       |   `-- QueuedEmailWorker.cs
|   |   |       `-- Services/
|   |   |           |-- IEmailJobHandler.cs
|   |   |           `-- FakeEmailJobHandler.cs
|   |   `-- tests/
|   |       `-- BackgroundJobQueueMinimal.Tests/
|   |           |-- BackgroundJobQueueMinimal.Tests.csproj
|   |           `-- BackgroundJobQueueTests.cs
|   `-- configuration-secrets-environments/
|       |-- ConfigPrecedenceMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   `-- ConfigPrecedenceMinimal/
|       |       |-- ConfigPrecedenceMinimal.csproj
|       |       |-- Program.cs
|       |       |-- appsettings.json
|       |       |-- appsettings.Development.json
|       |       |-- Diagnostics/
|       |       |   `-- SafeConfigSnapshot.cs
|       |       |-- Options/
|       |       |   |-- AppOptions.cs
|       |       |   `-- FeatureFlagOptions.cs
|       |       `-- Validation/
|       |           `-- AppOptionsValidator.cs
|       `-- tests/
|           `-- ConfigPrecedenceMinimal.Tests/
|               |-- ConfigPrecedenceMinimal.Tests.csproj
|               `-- ConfigurationTests.cs
|   `-- core-features-get-started/
|   `-- observability-opentelemetry/
|       |-- NativeAotEssentialsMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   `-- NativeAotEssentialsMinimal/
|       |       |-- NativeAotEssentialsMinimal.csproj
|       |       |-- Program.cs
|       |       |-- Models/
|       |       |   `-- ApiModels.cs
|       |       |-- Serialization/
|       |       |   `-- AppJsonSerializerContext.cs
|       |       `-- Services/
|       |           |-- ITextTransformer.cs
|       |           `-- TextTransformer.cs
|       `-- tests/
|           `-- NativeAotEssentialsMinimal.Tests/
|               |-- NativeAotEssentialsMinimal.Tests.csproj
|               `-- NativeAotEssentialsTests.cs
|-- blazor/
|   |-- create-interactive-ui-csharp-12/
|   |   |-- BlazorTodoMinimal.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- BlazorTodoMinimal/
|   |   |       |-- BlazorTodoMinimal.csproj
|   |   |       |-- Program.cs
|   |   |       |-- TodoState.cs
|   |   |       `-- Components/
|   |   |           |-- _Imports.razor
|   |   |           |-- App.razor
|   |   |           |-- Routes.razor
|   |   |           |-- Pages/
|   |   |           |   |-- NotFound.razor
|   |   |           |   `-- Todos.razor
|   |   |           `-- Shared/
|   |   |               `-- TodoList.razor
|   |   `-- tests/
|   |       `-- BlazorTodoMinimal.Tests/
|   |           |-- BlazorTodoMinimal.Tests.csproj
|   |           `-- TodoDashboardTests.cs
|   |-- forms-validation-masterclass/
|   |   |-- BlazorProfileValidation.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- BlazorProfileValidation/
|   |   |       |-- BlazorProfileValidation.csproj
|   |   |       |-- Program.cs
|   |   |       |-- Models/
|   |   |       |   `-- ProfileModel.cs
|   |   |       |-- Services/
|   |   |       |   `-- ProfileService.cs
|   |   |       |-- Validation/
|   |   |       |   `-- ProfileValidator.cs
|   |   |       `-- Components/
|   |   |           |-- _Imports.razor
|   |   |           |-- App.razor
|   |   |           |-- Routes.razor
|   |   |           |-- Pages/
|   |   |           |   |-- NotFound.razor
|   |   |           |   `-- ProfileSettings.razor
|   |   |           |-- Shared/
|   |   |           |   `-- FormTextField.razor
|   |   |           `-- Validation/
|   |   |               `-- FluentValidationBridge.razor
|   |   `-- tests/
|   |       `-- BlazorProfileValidation.Tests/
|   |           |-- BlazorProfileValidation.Tests.csproj
|   |           `-- ProfileSettingsTests.cs
|   `-- ssr-interactive-islands/
|       |-- BlazorCatalogIslands.slnx
|       |-- README.md
|       |-- src/
|       |   `-- BlazorCatalogIslands/
|       |       |-- BlazorCatalogIslands.csproj
|       |       |-- Program.cs
|       |       |-- Models/
|       |       |   `-- CatalogModels.cs
|       |       |-- Services/
|       |       |   `-- CatalogService.cs
|       |       `-- Components/
|       |           |-- _Imports.razor
|       |           |-- App.razor
|       |           |-- Routes.razor
|       |           |-- Pages/
|       |           |   |-- Catalog.razor
|       |           |   `-- NotFound.razor
|       |           |-- Shared/
|       |           |   |-- CartIsland.razor
|       |           |   |-- ProductCard.razor
|       |           |   `-- ReviewsSection.razor
|       `-- tests/
|           `-- BlazorCatalogIslands.Tests/
|               |-- BlazorCatalogIslands.Tests.csproj
|               `-- CatalogIslandTests.cs
|-- cloud-native/
|   |-- dockerize-aspnet-core-clean-images/
|   |   |-- ContainerizedApiMinimal.slnx
|   |   |-- Dockerfile
|   |   |-- .dockerignore
|   |   |-- compose.yaml
|   |   |-- README.md
|   |   |-- src/
|   |   |   |-- ContainerizedApiMinimal/
|   |   |   |   |-- ContainerizedApiMinimal.csproj
|   |   |   |   |-- Program.cs
|   |   |   |   |-- appsettings.json
|   |   |   |   `-- packages.lock.json
|   |   |   `-- ContainerHealthProbe/
|   |   |       |-- ContainerHealthProbe.csproj
|   |   |       |-- Program.cs
|   |   |       `-- packages.lock.json
|   |   `-- tests/
|   |       `-- ContainerizedApiMinimal.Tests/
|   |           |-- ContainerizedApiMinimal.Tests.csproj
|   |           `-- ContainerizedApiTests.cs
|   |-- health-resilience-zero-downtime/
|   |   |-- README.md
|   |   |-- ResilientOrdersMinimal.slnx
|   |   |-- src/
|   |   |   `-- ResilientOrdersMinimal/
|   |   |       |-- ResilientOrdersMinimal.csproj
|   |   |       |-- Program.cs
|   |   |       |-- Health/
|   |   |       |   |-- HealthResponseWriter.cs
|   |   |       |   |-- TrafficReadinessHealthCheck.cs
|   |   |       |   `-- TrafficReadinessState.cs
|   |   |       |-- Hosting/
|   |   |       |   `-- ShutdownReadinessService.cs
|   |   |       `-- Payments/
|   |   |           |-- PaymentGatewayClient.cs
|   |   |           |-- PaymentSimulationState.cs
|   |   |           `-- SimulatedPaymentHandler.cs
|   |   `-- tests/
|   |       `-- ResilientOrdersMinimal.Tests/
|   |           |-- ResilientOrdersMinimal.Tests.csproj
|   |           `-- HealthAndResilienceTests.cs
|   `-- polly-resilience/
|       |-- PollyCatalogResilience.slnx
|       |-- README.md
|       |-- src/
|       |   `-- PollyCatalogResilience/
|       |       |-- PollyCatalogResilience.csproj
|       |       |-- Program.cs
|       |       |-- Models/
|       |       |   `-- CatalogModels.cs
|       |       |-- Resilience/
|       |       |   |-- CatalogPipelineFactory.cs
|       |       |   |-- CatalogResilienceService.cs
|       |       |   `-- ResilienceTelemetry.cs
|       |       `-- Services/
|       |           |-- CatalogCache.cs
|       |           |-- CatalogDependency.cs
|       |           `-- CatalogHoldGate.cs
|       `-- tests/
|           `-- PollyCatalogResilience.Tests/
|               |-- PollyCatalogResilience.Tests.csproj
|               `-- CatalogResilienceTests.cs
|-- csharp-language/
|   |-- csharp-12-features/
|   |   |-- CSharp12RefactoringLab.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- CSharp12RefactoringLab/
|   |   |       |-- CSharp12RefactoringLab.csproj
|   |   |       |-- Program.cs
|   |   |       |-- Formatting/
|   |   |       |   `-- TodoFormatter.cs
|   |   |       |-- Models/
|   |   |       |   `-- TodoItem.cs
|   |   |       `-- Services/
|   |   |           `-- TodoService.cs
|   |   `-- tests/
|   |       `-- CSharp12RefactoringLab.Tests/
|   |           |-- CSharp12RefactoringLab.Tests.csproj
|   |           `-- CSharp12FeatureTests.cs
|   |-- high-performance-memory-management/
|   |   |-- HighPerformanceLogIngestor.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- HighPerformanceLogIngestor/
|   |   |       |-- HighPerformanceLogIngestor.csproj
|   |   |       |-- Program.cs
|   |   |       |-- Models/
|   |   |       |   `-- LogEntry.cs
|   |   |       |-- Parsing/
|   |   |       |   |-- LogLineDecoder.cs
|   |   |       |   `-- Utf8LogLineParser.cs
|   |   |       `-- Pipelines/
|   |   |           |-- LogIngestionResult.cs
|   |   |           `-- LogIngestor.cs
|   |   `-- tests/
|   |       `-- HighPerformanceLogIngestor.Tests/
|   |           |-- HighPerformanceLogIngestor.Tests.csproj
|   |           |-- HighPerformanceLogTests.cs
|   |           `-- TestSupport/
|   |               |-- ChunkedReadStream.cs
|   |               `-- SegmentedSequence.cs
|   |-- modern-patterns-result-pipeline/
|   |   |-- ResultPipelineLab.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- ResultPipelineLab/
|   |   |       |-- ResultPipelineLab.csproj
|   |   |       |-- Program.cs
|   |   |       |-- Core/
|   |   |       |   |-- Result.cs
|   |   |       |   `-- ResultExtensions.cs
|   |   |       |-- Models/
|   |   |       |   `-- ImportModels.cs
|   |   |       |-- Persistence/
|   |   |       |   `-- InMemoryProductStore.cs
|   |   |       `-- Pipeline/
|   |   |           |-- ImportPipeline.cs
|   |   |           |-- ParseStage.cs
|   |   |           |-- TransformStage.cs
|   |   |           `-- ValidateStage.cs
|   |   `-- tests/
|   |       `-- ResultPipelineLab.Tests/
|   |           |-- ResultPipelineLab.Tests.csproj
|   |           `-- ResultPipelineTests.cs
|-- aspnet-core/
|   |-- api-security-in-practice/
|   |   |-- ApiSecurityMinimal.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- ApiSecurityMinimal/
|   |   |       |-- ApiSecurityMinimal.csproj
|   |   |       |-- Program.cs
|   |   |       |-- Models.cs
|   |   |       |-- DemoStore.cs
|   |   |       |-- JwtTokenService.cs
|   |   |       `-- appsettings.json
|   |   `-- tests/
|   |       `-- ApiSecurityMinimal.Tests/
|   |           |-- ApiSecurityMinimal.Tests.csproj
|   |           `-- ApiSecurityTests.cs
|   |-- passkey-first-identity/
|   |   |-- PasskeyIdentityMinimal.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- PasskeyIdentityMinimal/
|   |   |       |-- PasskeyIdentityMinimal.csproj
|   |   |       |-- Program.cs
|   |   |       |-- appsettings.json
|   |   |       |-- Data/
|   |   |       |   |-- ApplicationDbContext.cs
|   |   |       |   `-- ApplicationUser.cs
|   |   |       |-- Endpoints/
|   |   |       |   |-- AntiforgeryEndpointExtensions.cs
|   |   |       |   `-- PasskeyEndpoints.cs
|   |   |       `-- wwwroot/
|   |   |           |-- index.html
|   |   |           `-- passkeys.js
|   |   `-- tests/
|   |       `-- PasskeyIdentityMinimal.Tests/
|   |           |-- PasskeyIdentityMinimal.Tests.csproj
|   |           |-- PasskeyEndpointTests.cs
|   |           `-- PasskeyIdentityFactory.cs
|   |-- build-web-api-dotnet-8/
|   |   |-- TodoApiMinimal.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- TodoApiMinimal/
|   |   |       |-- TodoApiMinimal.csproj
|   |   |       `-- Program.cs
|   |   `-- tests/
|   |       `-- TodoApiMinimal.Tests/
|   |           |-- TodoApiMinimal.Tests.csproj
|   |           `-- TodoApiTests.cs
|   |-- caching-outputcache-redis-invalidation/
|   |   |-- OutputCacheCatalogMinimal.slnx
|   |   |-- README.md
|   |   |-- src/
|   |   |   `-- OutputCacheCatalogMinimal/
|   |   |       |-- OutputCacheCatalogMinimal.csproj
|   |   |       `-- Program.cs
|   |   `-- tests/
|   |       `-- OutputCacheCatalogMinimal.Tests/
|   |           |-- OutputCacheCatalogMinimal.Tests.csproj
|   |           `-- OutputCacheTests.cs
|   `-- minimal-apis-real-world/
|       |-- MinimalApiPipeline.slnx
|       |-- README.md
|       |-- src/
|       |   `-- MinimalApiPipeline/
|       |       |-- MinimalApiPipeline.csproj
|       |       `-- Program.cs
|       `-- tests/
|           `-- MinimalApiPipeline.Tests/
|               |-- MinimalApiPipeline.Tests.csproj
|               `-- MinimalApiPipelineTests.cs
|-- ef-core/
|   |-- advanced-modeling-performance/
|   |   |-- EfCoreHotPathMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   `-- EfCoreHotPathMinimal/
|       |       |-- EfCoreHotPathMinimal.csproj
|       |       |-- Program.cs
|       |       |-- Data/
|       |       |   |-- CatalogDatabase.cs
|       |       |   `-- CatalogDbContext.cs
|       |       |-- Models/
|       |       |   |-- Product.cs
|       |       |   `-- ProductSummary.cs
|       |       |-- Queries/
|       |       |   `-- CatalogQueries.cs
|       |       `-- Services/
|       |           `-- CatalogWorkflow.cs
|       `-- tests/
|           `-- EfCoreHotPathMinimal.Tests/
|               |-- EfCoreHotPathMinimal.Tests.csproj
|               `-- EfCoreHotPathTests.cs
|   |-- modern-data-access-dotnet/
|       |-- EfCoreRelationshipsMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   `-- EfCoreRelationshipsMinimal/
|       |       |-- EfCoreRelationshipsMinimal.csproj
|       |       |-- Program.cs
|       |       |-- Data/
|       |       |   |-- RelationshipDatabase.cs
|       |       |   `-- RelationshipDbContext.cs
|       |       |-- Diagnostics/
|       |       |   `-- SelectCountingInterceptor.cs
|       |       |-- Models/
|       |       |   `-- RelationshipModels.cs
|       |       `-- Services/
|       |           `-- LoadingScenarios.cs
|       `-- tests/
|           `-- EfCoreRelationshipsMinimal.Tests/
|               |-- EfCoreRelationshipsMinimal.Tests.csproj
|               `-- EfCoreRelationshipsTests.cs
|   |-- multitenancy-softdelete-auditing/
|       |-- EfCoreTenantGuardrailsMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   `-- EfCoreTenantGuardrailsMinimal/
|       |       |-- EfCoreTenantGuardrailsMinimal.csproj
|       |       |-- Program.cs
|       |       |-- Context/
|       |       |   `-- TenantExecutionContext.cs
|       |       |-- Data/
|       |       |   |-- TenantDatabase.cs
|       |       |   `-- TenantDbContext.cs
|       |       |-- Interceptors/
|       |       |   `-- TenantAuditInterceptor.cs
|       |       |-- Models/
|       |       |   `-- TenantTask.cs
|       |       |-- Queries/
|       |       |   `-- TenantQueries.cs
|       |       `-- Services/
|       |           `-- TenantWorkflow.cs
|       `-- tests/
|           `-- EfCoreTenantGuardrailsMinimal.Tests/
|               |-- EfCoreTenantGuardrailsMinimal.Tests.csproj
|               `-- TenantGuardrailTests.cs
|   `-- testing-sqlite-inmemory-vs-inmemory/
|       |-- EfCoreProviderContrastMinimal.slnx
|       |-- README.md
|       |-- src/
|       |   `-- EfCoreProviderContrastMinimal/
|       |       |-- EfCoreProviderContrastMinimal.csproj
|       |       |-- Program.cs
|       |       |-- Data/
|       |       |   `-- ProviderDbContext.cs
|       |       |-- Models/
|       |       |   `-- ProviderModels.cs
|       |       |-- Providers/
|       |       |   |-- InMemoryTestDatabase.cs
|       |       |   `-- SqliteTestDatabase.cs
|       |       `-- Services/
|       |           `-- ProviderContrast.cs
|       `-- tests/
|           `-- EfCoreProviderContrastMinimal.Tests/
|               |-- EfCoreProviderContrastMinimal.Tests.csproj
|               `-- ProviderContrastTests.cs
|-- .github/
|   `-- workflows/
|       `-- build-samples.yml
|-- .gitignore
|-- LICENSE
`-- README.md
```

## Repository boundaries

This repository contains educational code samples only.

It does not contain:

* the DOTNET GUIDE website source code
* production credentials
* analytics configuration
* private deployment paths
* API keys
* complete production applications

The sample folders are intentionally smaller than their corresponding tutorials. Advanced setup, design discussion, database configuration, production hardening, and extended implementation guidance remain on the DOTNET GUIDE website.

## Versions and verification

Each sample identifies:

* its target .NET version
* its required NuGet package versions, when applicable
* its local model, database, or service requirements
* its last-reviewed date
* the commands needed to restore, build, and run it

Some lightweight samples may have no external package dependencies or service requirements.

Libraries and platforms related to AI, authentication, Aspire, distributed systems, databases, and vector search may change quickly. Check the sample's review date and current official documentation before adapting it to a newer SDK or package version.

## Independence

dotnet-guide.com is an independent educational website. It is not affiliated with, endorsed by, or connected to Microsoft Corporation.

Microsoft, .NET, C#, ASP.NET Core, Azure, and related names may be trademarks of Microsoft Corporation. Other product names belong to their respective owners.

## Corrections

Found a compile error or outdated API?

Open an issue and include:

* the sample path
* your .NET SDK version
* the command you ran
* the complete error message
* your operating system

Small and focused pull requests are also welcome.

## License

Repository-owned sample code is available under the [MIT License](LICENSE).

Third-party libraries remain subject to their own licenses.

## Website links

* [DOTNET GUIDE home](https://www.dotnet-guide.com/)
* [Tutorials](https://www.dotnet-guide.com/tutorials/)
* [Articles](https://www.dotnet-guide.com/articles/)
* [Editorial policy](https://www.dotnet-guide.com/editorial/)
* [About DOTNET GUIDE](https://www.dotnet-guide.com/about/)
