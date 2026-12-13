namespace CoreTest
{
	internal static class TestData
	{
		public static string Login => "user" + Guid.NewGuid().ToString("N")[..13];

		public static string Nickname => "nickname" + Guid.NewGuid().ToString("N")[..8];

		public static string GameName => "game" + Guid.NewGuid().ToString("N")[..8];

		public static string CategoryName => "categoey" + Guid.NewGuid().ToString("N")[..8];

		public static string Text => Guid.NewGuid().ToString("N")[..8];

		public static string VersionName => "1.0." + Random.Shared.Next(1, 9999);
	
		public const string Password = "Secret123!";
	}
}