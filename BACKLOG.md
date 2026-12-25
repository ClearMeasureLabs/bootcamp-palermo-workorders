# ChurchBulletin Modernization Backlog
**Branch:** feature/net11-upgrade | **Date:** 2026-12-25 | **Consolidated from 5 analysis agents**

## Legend
- **P0** = Security/critical — fix first
- **P1** = High priority — correctness, bugs, flakiness
- **P2** = Medium — modernization, code quality
- **P3** = Low — opportunistic, nice-to-have
- Effort: S (small, <1h), M (medium, 1-4h), L (large, >4h)

---

## P0 — SECURITY (fix immediately)

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| S1 | `ChurchBulletin.AppHost/ChurchBulletin.AppHost.csproj` | NU1904 Critical: Aspire.Dashboard.Sdk.linux-x64 13.1.2 (GHSA-4g86-54fm-h9h8); NU1903 High: Aspire.Hosting/YamlDotNet; NU1902 Moderate: MessagePack | Bump Aspire to 17.0.2 (see Aspire migration section) | M |
| S2 | `Core/Messaging/WebServiceMessage.cs:39` + `UI/Server/Controllers/SingleApiController.cs:25` | **Type injection**: `Type.GetType(TypeName, true)!` on client-controlled string — attacker can name any loadable type | Allowlist/dictionary of known remotable types; reject unknown with 400 | M |
| S3 | `DataAccess/Mappings/DataContext.cs:19` | `EnableSensitiveDataLogging()` unconditional — logs PII in all environments | Gate behind `IsDevelopment()` or config flag | S |
| S4 | `UI.Shared/Pages/Login.razor.cs:53`, `Components/WorkOrderChat.razor:87`, `Pages/ApplicationChat.razor:116` | Exception messages leaked to UI (`ex.Message` shown to user) | Log server-side; show generic friendly message | S |
| S5 | `UI/Server/ServerApplication.cs:219-223` | `/_demo/setneedsreboot/{value:bool}` unguarded — any user can degrade health checks | Guard with `IsDevelopment()`/`IsEnvironment("Testing")` | S |

---

## P1 — CORRECTNESS & BUGS

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| B1 | `UI.Shared/Components/WorkOrderChat.razor:77-82` + `LlmGateway/WorkOrderChatQuery.cs:8` | **Runtime bug**: `WorkOrderChatQuery` returns `ChatResponse` over WASM remoting — TypeLoadException at runtime | Create plain DTO `WorkOrderChatResult(string Text)` in Core; map in handler | S |
| B2 | `UI.Shared/Pages/WorkOrderManage.razor.cs` | Component uses `[Parameter] Id` but only `OnInitializedAsync` — navigating `/workorder/manage/1` → `/2` won't reload | Add `OnParametersSetAsync` to detect Id changes | S |
| B3 | `AcceptanceTests/*` (~135 tests) | Blanket `[Retry(2)]` masks real races | Fix actual races (timeouts, polling); keep Retry only for genuinely nondeterministic | M |
| B4 | `AcceptanceTests/AcceptanceTestBase.cs:89` | New Chromium browser per test (~135 launches) | Shared browser + per-test `BrowserContext` | M |
| B5 | `IntegrationTests/TestHostConfigurationTests.cs:27` | Process-global env var never cleaned; `new Random()` unseeded | try/finally cleanup; use `Random.Shared`/GUID | S |
| B6 | `UnitTests/UI.Shared/Pages/LoginPageTests.cs:497`, `MainLayoutTests.cs:256,274`, `AcceptanceTests/App/CopyrightFooterTests.cs:18,38` | Year-rollover flakes (assert current year) | Inject `TimeProvider`; freeze in tests | S |

---

## P1 — SYNC-OVER-ASYNC (test code, 7 files)

| ID | File | Lines | Fix | Effort |
|----|------|-------|-----|--------|
| A1 | `UnitTests/UI.Client/RemotableBusTests.cs` | 23,40,57,102 | `void` tests with `.Result` → `async Task` + `await` | S |
| A2 | `UnitTests/UI.Server/BusTests.cs` | 19,34,48 | Same | S |
| A3 | `UnitTests/Worker/WorkerRemotableBusTests.cs` | 47,56,78 | `.GetAwaiter().GetResult()` in `Should.Throw<>` → `await Assert.ThrowsAsync` | S |
| A4-A7 | `UnitTests/UI.Shared/MainLayoutTests.cs:649`, `ApplicationChatTests.cs:121`, `SettingsTests.cs:82`, `WorkOrderSearchTests.cs:31` | `Login(...).GetAwaiter().GetResult()` in helpers | Make helpers `async` | S |

---

## P2 — ASPIRE 17 MIGRATION (AppHost)

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| Asp1 | `ChurchBulletin.AppHost/ChurchBulletin.AppHost.csproj` | `Aspire.AppHost.Sdk/13.1.2` obsolete (ASPIRE012); tops out at net10.0 | Replace with `Microsoft.NET.Sdk` + `Aspire.Hosting.AppHost` 17.0.2 + `Aspire.Hosting.Dotnet` 17.0.2 | S |
| Asp2 | `ChurchBulletin.AppHost/AppHost.cs` | `AddProject<Projects.X>` obsolete in Aspire 17 | `AddDotnetProject("ui-server", "../UI/Server/UI.Server.csproj")` | S |
| Asp3 | `ChurchBulletin.AppHost/ChurchBulletin.AppHost.csproj` | `ProjectReference` items no longer needed with path-based API | Delete both ProjectReference items | S |
| Asp4 | `ChurchBulletin.AppHost/ChurchBulletin.AppHost.csproj:8` | `UserSecretsId` copy-pasted from Worker | Change to unique GUID or remove | S |
| Asp5 | `ChurchBulletin.AppHost/ChurchBulletin.AppHost.csproj:13` | MessagePack pin 2.5.302 still triggers NU1902 | Verify if Aspire 17 brings patched version; remove pin if fixed | S |

---

## P2 — DEPENDENCY MODERNIZATION

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| D1 | `UI.Shared/UI.Shared.csproj:20`, `UI/Client/UI.Client.csproj:15` (+ Core/DataAccess/LlmGateway/McpServer) | MediatR pinned 12.4.1 | Upgrade to 13.x (review breaking changes) | S |
| D2 | `UI/Client/UIClientServiceRegistry.cs:27,32-33`, `UI/Server/UIServiceRegistry.cs:33-36` | Duplicate `AddMediatR` registrations (same assembly scanned 2-3×) | Consolidate to single call per host | S |
| D3 | `UI.Shared/UI.Shared.csproj:21`, `UI/Client/UI.Client.csproj:21` | `Toolbelt.Blazor.SpeechRecognition` 1.0.0 (stale) vs SpeechSynthesis 11.0.0 | Upgrade to current version | S |
| D4 | `UI/Client/UI.Client.csproj:17-19`, `UI.Shared/UI.Shared.csproj:18-19` | Explicit Components packages duplicate SDK transitive refs | Remove explicit refs; let SDK manage | S |
| D5 | `LlmGateway/LlmGateway.csproj:17` | `Logging.Console` in class library (only needed in entry points) | Remove | S |
| D6 | `LlmGateway/LlmGateway.csproj:19` | Redundant `AI.Abstractions` (transitive of AI) | Remove | S |
| D7 | `Core/Core.csproj`, `DataAccess/DataAccess.csproj` | NU1510: `Logging.Abstractions` explicitly referenced but auto-provided in .NET 11 | Remove explicit PackageReference | S |
| D8 | `McpServer/McpServer.csproj:26-29`, `UI/Server/UI.Server.csproj:29-32` | Redundant OTel package refs (ServiceDefaults provides them) | Remove 4 refs from each | S |

---

## P2 — CODE QUALITY & MODERNIZATION

### Time handling (standardize on TimeProvider)
| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| T1 | `DataAccess/Handlers/ForecastQueryHandler.cs:31` | `DateTime.Now.AddDays(i)` | Inject `TimeProvider`; use `GetUtcNow()` | S |
| T2 | `DataAccess/Handlers/WorkOrderQueryFilters.cs:41` | `DateTime.UtcNow.Date` bypasses testable time | Inject `TimeProvider` | S |
| T3 | `UI/Api/Controllers/WeatherForecastController.cs:36` | `DateTime.Now.AddDays(index)` | Use `TimeProvider` or `UtcNow` | S |
| T4 | `UI.Shared/Pages/Login.razor:70` | `@DateTime.Now.Year` copyright | Inject `TimeProvider` or use `UtcNow` | S |

### Collection expressions (C# 12)
| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| C1 | `Core/Model/WorkOrder.cs:128`, `Employee.cs:39` | `new List<T>()` / `new HashSet<Role>()` | Use `[]` collection expressions | S |
| C2 | `Core/Model/WorkOrderStatus.cs:82-84` | Static `GetAllItems()` allocates array every call | Cache in `static readonly` field | S |
| C3 | `Core/Services/Impl/StateCommandList.cs:10-27` | `new List<IStateCommand>` + `.ToArray()` | Collection expressions + return array directly | S |
| C4 | `Worker/Sagas/AiBotWorkerOrder/AiBotWorkOrderSaga.cs:54` | `new List<ChatMessage>()` with initializer | `[new ChatMessage(...)]` | S |
| C5 | `Core/Import/WorkOrderBulkImportCsvParser.cs:49,83,201` | `new List<T>()` / `new Dictionary<,>()` | Collection expressions where possible | S |

### Primary constructors
| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| PC1 | `DataAccess/Mappings/DataContext.cs:12-16` | Manual constructor + field assignment | Primary constructor | S |
| PC2 | `Worker/Handlers/TracerBulletHandler.cs:11-18` | Explicit constructor (guardrail comment) | Primary constructor; remove ReSharper disable | S |

### EF Core patterns
| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| EF1 | `DataAccess/Handlers/EmployeeQueryHandler.cs:17,25` | String-based `Include("Roles")` | Type-safe lambda `.Include(e => e.Roles)` | S |
| EF2 | `DataAccess/Handlers/AddAttachmentMetadataCommandHandler.cs:8` | Injects `DbContext` instead of concrete `DataContext` | Use `DataContext` (verify DI first) | S |

### Logging (structured logging)
| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| L1 | `DataAccess/CanConnectToDatabaseHealthCheck.cs:25` | Interpolated string as message template | `LogWarning("...{ProviderName}", providerName)` | S |
| L2 | `UI/Client/HealthChecks/RemotableBusHealthCheck.cs:16` | `result.ToString()` as template | Structured template | S |
| L3 | `UI/Client/HealthChecks/ServerHealthCheck.cs:14` | Same | Same | S |
| L4 | `DataAccess/Handlers/StateCommandHandler.cs:41-42` | Pre-built interpolated string | Structured template | S |
| L5 | `UI/Server/Is64BitProcessHealthCheck.cs:12-13` | Concatenated description | Structured template | S |
| L6 | `LlmGateway/CanConnectToLlmServerHealthCheck.cs:33` | Dynamic message | Structured template | S |
| L7 | `DataAccess/Mappings/DataContext.cs:14` | `ToString()` as template | Structured template | S |

### String concatenation (hot paths)
| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| SC1 | `Core/Model/WorkOrder.cs:92,107` | `+` concatenation in `ToString()`/`GetMessage()` | Interpolation | S |
| SC2 | `Core/Model/EntityBase.cs:21` | `base.ToString() + "-" + Id` | Interpolation | S |
| SC3 | `DataAccess/Mappings/DataContext.cs:44` | `base.ToString() + "-" + GetHashCode()` | Interpolation | S |

### Other modernization
| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| M1 | `Core/Model/WeatherForecast.cs:11` | Mutable record (`{ get; set; }`) | Positional record or `init` setters | S |
| M2 | `Worker/Sagas/AiBotWorkerOrder/AiBotWorkOrderSagaState.cs` | `WorkOrder` property `null!` initialized | Nullable `WorkOrder?` + null checks | S |
| M3 | `Database/Console/QuietLog.cs:1-35` | `Console.WriteLine` instead of `AnsiConsole` | Use `AnsiConsole` for consistency | S |
| M4 | `Dockerfile` | `FROM mcr.microsoft.com/dotnet/aspnet:10.0` but projects target net11.0 | Change to `aspnet:11.0` | S |
| M5 | `McpServer/McpServerApplication.cs:43`, `UI/Server/ServerApplication.cs:125` | Hardcoded `ServerInfo.Version = "1.0.0"` | Derive from `AssemblyInformationalVersionAttribute` | S |

---

## P2 — MCP & LLM MODERNIZATION

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| MCP1 | `McpServer/Tools/WorkOrderTools.cs`, `EmployeeTools.cs`, `Resources/ReferenceResources.cs` | Tools return `Task<string>` with manual JSON serialize | `UseStructuredContent = true`; return typed objects | M |
| MCP2 | `McpServer/McpServerApplication.cs:67`, `UI/Server/ServerApplication.cs:127` | `WithHttpTransport()` relies on SDK default (stateless) | Explicitly set `SessionMode = HttpServerSessionMode.Stateless` | S |
| MCP3 | `ChurchBulletin.ServiceDefaults/Extensions.cs:69-73` | `AddSource` missing `"ModelContextProtocol"` | Add MCP ActivitySource | S |
| MCP4 | `McpServer/McpServerApplication.cs` | Standalone host missing `AddServiceDefaults()` — no OTel/health/discovery | Add `builder.AddServiceDefaults()` | S |
| LLM1 | `LlmGateway/ChatClientFactory.cs` | Creates new `AzureOpenAIClient` per call; HTTP config round-trip per call in Worker | Cache `IChatClient` singleton; use `IOptions<ChatClientConfig>` | M |
| LLM2 | `LlmGateway/TracingChatClient.cs`, `ChatActivityTracing.cs` | Hand-rolled tracing; non-standard tags; unused helper | Replace with MEAI `.UseOpenTelemetry()` (GenAI semconv) | M |
| LLM3 | `LlmGateway/ApplicationChatHandler.cs:69-85` | 4 inline system prompts; hardcoded 9-line scheduling prompt | Extract to config/resources; use `ChatOptions.Instructions` | M |

---

## P2 — TEST MODERNIZATION

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| TT1 | All test csproj | Package drift: NUnit 4.3.2→4.6.1, adapter 5.0→6.4, analyzers 4.9→4.16, Test.Sdk 17.14→18.13, coverlet 6.0→10.1, bunit 2.9→2.15, Playwright 1.54→1.66 | One "test stack refresh" PR | S |
| TT2 | 13 UnitTests files + 2 IntegrationTests files (118 call sites) | Mixed NUnit `Assert.That` + Shouldly in same files | Convert to Shouldly (repo convention) | M |
| TT3 | `UnitTests/UI.Shared/Pages/WorkOrderManage*.cs` (12 files) | ~43 duplicate hand-rolled stubs (StubBus ×10, StubWorkOrderBuilder ×11, etc.) | Create `UnitTests/TestDoubles/` with shared stubs | L |
| TT4 | `UnitTests/UI.Shared/Pages/LoginPageTests.cs` | 903-line fixture, 41× duplicated setup | Extract `CreateLoginContext()` helper | S |
| TT5 | 12 `WebApplicationFactory` subclasses | Copy-pasted config (20 sites) | Parameterized `TestWebApplicationFactory(overrides)` base | M |
| TT6 | `AcceptanceTests/McpServer/*.cs` (10 fixtures) | `McpTestHelper` connect/teardown boilerplate ×11 | Shared `McpTestBase` fixture | S |
| TT7 | `UnitTests/Database/DatabaseUpgradeLoggingTests.cs:21-33,45-77` | `Console.SetOut/SetError` global mutation — parallel-unsafe | Inject `TextWriter` seam; assert on it | S |
| TT8 | `AcceptanceTests/AcceptanceTestBase.cs:388`, `AIAgents/AutoReformatAgentTests.cs:34`, etc. | `Task.Delay` polling loops (fixed delay) | Exponential backoff helper; or await command result | S |
| TT9 | `IntegrationTests/DataAccess/DatabaseTests.cs` | Test class used as utility 77× (`new DatabaseTests().Clean()`) | Extract `DatabaseCleaner`/`DemoDataLoader` as static helpers | M |
| TT10 | `IntegrationTests/ZDataLoader.cs` | `[TestFixture]` whose `[Test]` mutates shared DB; "Z" prefix order hack | Move seeding to `[SetUpFixture]` | M |

---

## P2 — ARCHITECTURE (larger refactors)

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| ~~ARCH1~~ | `UI/Client`, `UI/Server`, `UI.Shared` | ~~Classic Blazor WASM-only~~ | **SKIPPED (user decision 2026-12-25):** keep the WASM + BlazorMvc + RemotableBus architecture. A Blazor Web App `@rendermode` migration would replace the WASM/RemotableBus model and conflict with keeping BlazorMvc. Do NOT action. | — |
| ~~ARCH2~~ | `UI.Shared/AppComponentBase.cs` + ~10 components | ~~Palermo.BlazorMvc dependency~~ | **MOOT (user decision):** BlazorMvc is KEPT and upgraded to 3.0.0 (modernized for net11 + AOT). Do NOT remove it. | — |
| ARCH3 | `UI/Api/Controllers` (7 trivial controllers) | Single-action MVC controllers | Convert to minimal APIs | M |
| ARCH4 | `UI/Server/RateLimiting/*` (~200 lines) | Hand-rolled rate-limiting middleware | Built-in `AddRateLimiter` + `PartitionedRateLimiter` | M |
| ARCH5 | `UI/Server/ApiKeyAuthenticationMiddleware.cs` | Custom API-key auth middleware | `AuthenticationHandler` pattern | M |
| ARCH6 | `IntegrationTests.csproj` → UnitTests; `AcceptanceTests.csproj` → IntegrationTests | Test projects reference each other's test types | Extract shared `TestSupport` library | L |

---

## P3 — LOW PRIORITY / OPPORTUNISTIC

| ID | File | Issue | Fix | Effort |
|----|------|-------|-----|--------|
| P3a | Various | C# 14 features not adopted (field-backed props, extension members) | Opportunistic adoption | S |
| P3b | `DataAccess/Mappings/WorkOrderMap.cs:33-34` | `AutoInclude()` may cause N+1/over-fetching | Audit queries; explicit includes | M |
| P3c | `Core/Model/EntityBase.cs` | `new()` constraint requires parameterless ctor | Consider removing (breaking change) | L |
| P3d | `AcceptanceTests/ServerFixture.cs:18` | `AppDomain.CurrentDomain.BaseDirectory` | `AppContext.BaseDirectory` | S |
| P3e | `IntegrationTests/TestHostConfigurationTests.cs:15,25` | `Console.WriteLine` diagnostics | `TestContext.Out.WriteLine` | S |
| P3f | `UnitTests/ObjectMother.cs:42-88` | Hand-rolled reflection comparer | Replace with Shouldly 5 `ShouldBeEquivalentTo` (when GA) | S |

---

## RECOMMENDED IMPLEMENTATION SEQUENCE (status as of 2026-12-25)

### DONE
- Wave 1: S1-S5 (security), B1-B2 (bugs), Asp1-Asp5 (Aspire 17) ✅
- Wave 2: A1-A7 (sync-over-async), B5-B6 (flakiness), D1-D8 (deps), T1-T4/C1-C5/PC1-PC2/EF1-EF2 (code quality), L1-L7/SC1-SC3/M1-M5 (logging+misc) ✅
- Wave 3: MCP1-MCP4, LLM1-LLM3, TT1-TT10 (test modernization + dedup), ARCH3-ARCH5 (minimal APIs/rate-limit/auth) ✅
- Extras: BlazorMvc 3.0.0 upgrade, round-trip allowlist test fix ✅

### DONE (since 17:09 dispatch)
- ARCH6 (TestSupport library extraction) ✅ — commit e689ff5e: shared `src/TestSupport/` classlib; IntegrationTests→TestSupport, AcceptanceTests→TestSupport; test-project cross-references removed. Verified: full Release build 0 errors, UnitTests 940/940.
- B3/B4 (acceptance-test flakiness) ✅ — commit 8cc409fd: shared Chromium + per-test BrowserContext; Retry(2) removed from 129 deterministic tests, kept on 5 genuinely nondeterministic ones (annotated).

### SKIPPED / MOOT (do NOT action)
- ~~ARCH1~~ Blazor Web App migration — SKIPPED (user decision: keep WASM+BlazorMvc+RemotableBus)
- ~~ARCH2~~ Remove BlazorMvc — MOOT (BlazorMvc kept + upgraded to 3.0.0)

### REMAINING (low priority / opportunistic)
- P3a-P3f: mostly assessed as no-action or blocked (P3b AutoInclude fine, P3c breaking, P3f waits on Shouldly 5 GA). P3d/P3e already done.
- 5.3 C# 14 polish (`field`-backed props, `System.Threading.Lock`) — S, opportunistic only.
- 1.6 SQL Server AppHost resource — optional M, local-dev convenience.
- Environmental test gaps (not code regressions): BuildGates tests need `pwsh`; one employee-ordering test needs ICU (culture-aware sort). Both pass on a normal machine.