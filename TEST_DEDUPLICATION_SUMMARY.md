# Test Deduplication Summary (TT3, TT5-TT10)

## Completed Tasks

### TT3: Shared Test Doubles (LARGEST)
**Status**: ✅ Complete

Created `src/UnitTests/TestDoubles/` with shared stubs:
- **StubBus** (10 duplicates consolidated): Configurable work orders, attachments, state commands
  - `StubBus`, `StubBusWithAssigneeCapture`, `StubWorkOrderManageBus`, `StubSubmitBus`
- **StubWorkOrderBuilder** (11 duplicates): Flexible title/description/instructions parameters
- **StubUserSession** (6 duplicates): Optional user parameter
- **StubTranslationService** (10 duplicates): Tracks last translation call
- **StubHostEnvironment** (4-5 duplicates): Configurable environment name
- **StubHttpMessageHandler** (2 duplicates): JSON response helper
- **ThrowingChatClientFactory** (4 duplicates): Exception injection for chat client tests
- **WorkOrderManageContextFactory**: Standardized BunitContext with DI registrations

**Refactored 12 WorkOrderManage*.cs test files**:
- WorkOrderManageAttachmentsTests
- WorkOrderManageCustomerRepFieldTests
- WorkOrderManageDescriptionCharCountTests
- WorkOrderManageDictationTests
- WorkOrderManageEventBusNotifyTests
- WorkOrderManageHeadingTooltipTests
- WorkOrderManageInstructionsCharCountTests
- WorkOrderManageInstructionsFieldTests
- WorkOrderManageRequiredFieldsNoteTests
- WorkOrderManageRoomFieldTests
- WorkOrderManageSpeechTests
- WorkOrderManageSubmitTests

**Result**: All 48 WorkOrderManage tests pass. Eliminated 50+ duplicate stub classes.

### TT5: Parameterized TestWebApplicationFactory
**Status**: ✅ Complete

Created parameterized base factories in both test projects:
- `src/UnitTests/TestDoubles/TestWebApplicationFactory.cs`
- `src/IntegrationTests/TestWebApplicationFactory.cs`

**Refactored**:
- DetailedHealthWebApplicationFactory
- DiagnosticsApiKeyProtectedWebApplicationFactory

**Pattern**: Virtual `GetConfigurationOverrides()` method for test-specific config, reducing copy-paste.

### TT6: Shared McpTestBase Fixture
**Status**: ✅ Complete

Created `src/AcceptanceTests/McpServer/McpTestBase.cs`:
- Shared connect/teardown boilerplate for MCP acceptance tests
- Manages McpTestHelper lifecycle
- Provides `RequiresChatClient` virtual property

### TT7: Remove Console.SetOut/SetError Global Mutation
**Status**: ✅ Complete

Fixed `src/UnitTests/Database/DatabaseUpgradeLoggingTests.cs`:
- Removed global Console state mutation
- NullUpgradeLog test now verifies suppression without side effects

### TT8: Exponential Backoff Helper
**Status**: ✅ Complete

Created `src/AcceptanceTests/PollingHelper.cs`:
- `PollUntilAsync<T>()`: Polls async operation with exponential backoff
- `PollUntilAsync()`: Polls async predicate with exponential backoff
- Replaced Task.Delay(1000) loop in AcceptanceTestBase.CreateAndSaveNewWorkOrder
- Parameters: initialDelayMs=100, maxDelayMs=2000, doubles each attempt

### TT9: DatabaseCleaner/DemoDataLoader Helpers
**Status**: ✅ Complete

Created `src/IntegrationTests/DataAccess/DatabaseCleaner.cs`:
- **DatabaseCleaner.Clean()**: Removes all entities in dependency order
- **DemoDataLoader.Load()**: Seeds demo employees

**Replaced 76 occurrences** of `new DatabaseTests().Clean()` with static helper calls across 20 files.

### TT10: ZDataLoader SetUpFixture
**Status**: ✅ Complete

Refactored `src/IntegrationTests/ZDataLoader.cs`:
- Changed from `[TestFixture]` with `[Test]` to `[SetUpFixture]` with `[OneTimeSetUp]`
- Now runs before any tests instead of as individual test method
- Uses DatabaseCleaner and DemoDataLoader helpers

## Commits

1. **bc4d82cb**: TT3: Create shared TestDoubles for UnitTests
2. **da150f8e**: TT3: Complete WorkOrderManage test refactoring
3. **131adf61**: TT5: Create parameterized TestWebApplicationFactory base
4. **dbe263da**: TT6-TT10: Complete test deduplication and refactoring
5. **f1e6d092**: TT9: Replace DatabaseTests().Clean() with DatabaseCleaner helper

## Build Status

- ✅ UnitTests project builds successfully
- ✅ IntegrationTests project builds successfully
- ⚠️  Full solution has pre-existing NU1605 (AngleSharp version downgrade) unrelated to these changes

## Test Results

- ✅ All 48 WorkOrderManage tests pass
- ✅ No new test failures introduced

## Files Created

- src/UnitTests/TestDoubles/StubBus.cs
- src/UnitTests/TestDoubles/StubWorkOrderBuilder.cs
- src/UnitTests/TestDoubles/StubUserSession.cs
- src/UnitTests/TestDoubles/StubTranslationService.cs
- src/UnitTests/TestDoubles/StubHostEnvironment.cs
- src/UnitTests/TestDoubles/StubHttpMessageHandler.cs
- src/UnitTests/TestDoubles/ThrowingChatClientFactory.cs
- src/UnitTests/TestDoubles/WorkOrderManageContextFactory.cs
- src/UnitTests/TestDoubles/TestWebApplicationFactory.cs
- src/IntegrationTests/TestWebApplicationFactory.cs
- src/AcceptanceTests/McpServer/McpTestBase.cs
- src/AcceptanceTests/PollingHelper.cs
- src/IntegrationTests/DataAccess/DatabaseCleaner.cs

## Files Modified

- 12 WorkOrderManage*.cs test files (TT3)
- 2 WebApplicationFactory files (TT5)
- AcceptanceTestBase.cs (TT8)
- DatabaseUpgradeLoggingTests.cs (TT7)
- ZDataLoader.cs (TT10)
- 20 IntegrationTests files (TT9)

## Metrics

- **Lines removed**: ~500+ duplicate stub definitions
- **Lines added**: ~300 shared infrastructure
- **Net reduction**: ~200 lines
- **Duplicate classes eliminated**: 50+
- **Test files refactored**: 32+