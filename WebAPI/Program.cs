namespace WebAPI
{
	using Core;

	using Database;
	using Database.Repositories;

	using Microsoft.AspNetCore.Authentication.JwtBearer;
	using Microsoft.AspNetCore.Server.Kestrel.Core;
	using Microsoft.IdentityModel.Tokens;

	public class Program
	{
		public static async Task Main(string[] args)
		{
			WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

			builder.Services.AddControllers();
			builder.Services.AddOpenApi();

			builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
			.AddJwtBearer(options =>
			{
				options.TokenValidationParameters = Auth.JwtValidationParameters;
				options.Events = new JwtBearerEvents
				{
					OnMessageReceived = context =>
					{
						if (context.Request.Cookies.TryGetValue("access_token", out string? token))
							context.Token = token;
						else
							context.Token = "<Missing>";

						return Task.CompletedTask;
					},
					OnAuthenticationFailed = async context =>
					{
						if (!context.Request.Cookies.TryGetValue("refresh_token", out string? refreshToken_) ||
							!Guid.TryParse(refreshToken_, out Guid refreshToken))
							return;

						AuthTokens? tokens = await Auth.AuthorizeAsync(refreshToken,
							context.Request.Headers.UserAgent.ToString());

						if (tokens is null)
							return;

						CookieOptions cookieOptions = new()
						{
							HttpOnly = true,
							Secure = context.Request.IsHttps,
							SameSite = SameSiteMode.Strict,
							Path = "/"
						};

						context.Response.Cookies.Append("access_token", tokens.AccessToken, cookieOptions);
						context.Response.Cookies.Append("refresh_token", tokens.RefreshToken.ToString(), cookieOptions);

						context.Principal = await Auth.AuthorizeAsync(tokens.AccessToken);

						context.Success();
					}
				};
			});

			builder.Services.Configure<KestrelServerOptions>(options =>
			{
				options.AllowSynchronousIO = true;
			});

			builder.Services.AddAuthorization();

			WebApplication app = builder.Build();

			if (app.Environment.IsDevelopment())
			{
				Environment.SetEnvironmentVariable("DATABASE_CONNECTION_STRING",
					"Host=localhost;Port=5432;Database=flat_launcher_test;Username=postgres;Password=1234;");

				Environment.SetEnvironmentVariable("JWT_ISSUER", "MyBackendTest");
				Environment.SetEnvironmentVariable("JWT_AUDIENCE", "MyFrontendTest");
				Environment.SetEnvironmentVariable("JWT_SECRET", "testtesttesttesttesttesttesttesttesttesttesttesttesttesttesttest");
				Environment.SetEnvironmentVariable("PEPPER", "testtesttesttest");

				app.MapOpenApi();
				app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "v1"));
			}

			await Database.MigrateAsync();
			await Auth.CleanExpiredSessionsAsync();

			app.UseCors(policy =>
			{
				policy.AllowCredentials();
				policy.AllowAnyMethod();
				policy.AllowAnyHeader();
				policy.SetIsOriginAllowed(origin => true);
			});

			app.UseHttpsRedirection();
			app.UseAuthentication();
			app.UseAuthorization();
			app.MapControllers();

			app.Run();
		}
	}
}
