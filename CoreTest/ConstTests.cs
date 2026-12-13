namespace CoreTest
{
	using Core;

	using Xunit;

	public class ConstTests
	{
		[Fact]
		public void Limits_HavePositiveValues()
		{
			Assert.True(Limits.CommentQueryLimit > 0);
			Assert.True(Limits.GamesQueryLimit > 0);
			Assert.True(Limits.UsersQueryLimit > 0);
			Assert.True(Limits.MaxGameVersionSize > 0);
			Assert.True(Limits.MaxImageSize > 0);
			Assert.True(Limits.MaxAvatarSize > 0);
			Assert.True(Limits.CategoriesQueryLimit > 0);
		}

		[Fact]
		public void Roles_MatchCheckConstraint()
		{
			Assert.Equal("administrator", Roles.Administrator);
			Assert.Equal("moderator", Roles.Moderator);
			Assert.Equal("user", Roles.User);
		}
	}
}