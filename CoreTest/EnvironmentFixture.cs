namespace CoreTest
{
	using Database;

	using Xunit;

	public sealed class EnvironmentFixture
	{
		public EnvironmentFixture()
		{
			Environment.SetEnvironmentVariable("DATABASE_CONNECTION_STRING",
				"Host=localhost;Port=5432;Database=flat_launcher_test;Username=postgres;Password=1234;");

			Environment.SetEnvironmentVariable("JWT_ISSUER", "MyBackendTest");
			Environment.SetEnvironmentVariable("JWT_AUDIENCE", "MyFrontendTest");
			Environment.SetEnvironmentVariable("JWT_SECRET", "testtesttesttesttesttesttesttesttesttesttesttesttesttesttesttest");
			Environment.SetEnvironmentVariable("PEPPER", "testtesttesttest");

			Task.Run(async () => await Database.MigrateAsync()).GetAwaiter().GetResult();
		}
	}

	[CollectionDefinition(Name)]
	public sealed class EnvironmentCollection : ICollectionFixture<EnvironmentFixture>
	{
		public const string Name = "env";
	}
}