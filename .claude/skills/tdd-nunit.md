# TDD with NUnit Skill

## Test Structure
- Arrange / Act / Assert pattern
- One assert per test (prefer)
- Descriptive test names: `MethodName_Scenario_ExpectedResult`
- **Domain entity creation in tests MUST use object initializer syntax** (NEVER parameterized constructors). Test helper methods like `CreateTestNomination()` must follow this rule too.

## Test Categories
- `[Category("Unit")]` for pure logic tests
- `[Category("Integration")]` for tests requiring TestContainers
- **Always run `nuke` (default target: `AllTests`) to execute both categories**

## TestContainers Usage
- SQL Server: `new MsSqlContainer("mcr.microsoft.com/mssql/server:2022-latest")`
- RabbitMQ: `new RabbitMqContainer("rabbitmq:3-management")`
- Start containers in `[OneTimeSetUp]`, dispose in `[OneTimeTearDown]`

## Migration Testing
- Apply Fluent Migrator migrations to a TestContainers SQL Server
- Verify schema exists and matches expected structure
- Test both Up and Down migrations
