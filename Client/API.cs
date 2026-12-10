namespace Client
{
	using System;
	using System.Collections.Generic;
	using System.Configuration;
	using System.IO;
	using System.Net;
	using System.Net.Http;
	using System.Net.Http.Json;
	using System.Security.Cryptography;
	using System.Text;
	using System.Text.Json;
	using System.Windows;

	using DeviceId;

	public static class API
	{
		private static readonly string _cookiesPath = Path.Combine(AppContext.BaseDirectory, "cookies.json");

		private static readonly CookieContainer _cookieContainer = new();
		private static readonly HttpClientHandler _handler = new()
		{
			CookieContainer = _cookieContainer,
			UseCookies = true
		};
		private static readonly HttpClient _client = new(_handler)
		{
			BaseAddress = new(
				ConfigurationManager.AppSettings["API"]
				?? throw new ArgumentException("Нет URL API в конфигурации.")
			)
		};

		public static IEnumerable<Cookie> Cookies => _cookieContainer.GetAllCookies();

		public static void Logout()
		{
			foreach (Cookie cookie in Cookies)
				cookie.Expired = true;

			SaveCookies();
		}

		static API()
		{
			string deviceId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(new DeviceIdBuilder()
				.AddMachineName()
				.AddOsVersion()
				.AddUserName()
				.OnWindows(builder =>
					builder.AddMachineGuid()
						.AddWindowsDeviceId()
						.AddWindowsProductId())
				.ToString())));

			_client.DefaultRequestHeaders.UserAgent.ParseAdd(deviceId);
		}

		public static async Task<(TResponse? Response, string? Error)> GetAsync<TResponse>(string url)
		where TResponse : class
		{
			try
			{
				using HttpResponseMessage response = await _client.GetAsync(url);

				if (!response.IsSuccessStatusCode)
					return (null, response.StatusCode.ToString() + ": " + response.ReasonPhrase);

				TResponse? obj = await response.Content.ReadFromJsonAsync<TResponse>();

				if (obj is null)
					return (null, "Response is null.");

				return (obj, null);
			}
			catch (HttpRequestException e) { return (null, e.Message); }
			catch (JsonException e) { return (null, e.Message); }
		}

		public static async Task<string?> GetAsync(string url)
		{
			try
			{
				using HttpResponseMessage response = await _client.GetAsync(url);

				if (!response.IsSuccessStatusCode)
					return response.StatusCode.ToString() + ": " + response.ReasonPhrase;

				return null;
			}
			catch (HttpRequestException e) { return e.Message; }
			catch (JsonException e) { return e.Message; }
		}

		public static async Task<(TResponse? Response, string? Error)> PostAsync<TRequest, TResponse>(string url, TRequest request)
		where TRequest : class
		where TResponse : class
		{
			try
			{
				using HttpResponseMessage response = await _client.PostAsJsonAsync(url, request);

				if (!response.IsSuccessStatusCode)
					return (null, response.StatusCode.ToString() + ": " + response.ReasonPhrase);

				TResponse? obj = await response.Content.ReadFromJsonAsync<TResponse>();

				if (obj is null)
					return (null, "Response is null.");

				return (obj, null);
			}
			catch (HttpRequestException e) { return (null, e.Message); }
			catch (JsonException e) { return (null, e.Message); }
		}

		public static async Task<string?> PostAsync<TRequest>(string url, TRequest request)
		where TRequest : class
		{
			try
			{
				using HttpResponseMessage response = await _client.PostAsJsonAsync(url, request);

				if (!response.IsSuccessStatusCode)
					return response.StatusCode.ToString() + ": " + response.ReasonPhrase;

				return null;
			}
			catch (HttpRequestException e) { return e.Message; }
			catch (JsonException e) { return e.Message; }
		}

		public static async Task<(TResponse? Response, string? Error)> PutAsync<TRequest, TResponse>(string url, TRequest request)
		where TRequest : class
		where TResponse : class
		{
			try
			{
				using HttpResponseMessage response = await _client.PutAsJsonAsync(url, request);

				if (!response.IsSuccessStatusCode)
					return (null, response.StatusCode.ToString() + ": " + response.ReasonPhrase);

				TResponse? obj = await response.Content.ReadFromJsonAsync<TResponse>();

				if (obj is null)
					return (null, "Response is null.");

				return (obj, null);
			}
			catch (HttpRequestException e) { return (null, e.Message); }
			catch (JsonException e) { return (null, e.Message); }
		}

		public static async Task<string?> PutAsync<TRequest>(string url, TRequest request)
		where TRequest : class
		{
			try
			{
				using HttpResponseMessage response = await _client.PutAsJsonAsync(url, request);

				if (!response.IsSuccessStatusCode)
					return response.StatusCode.ToString() + ": " + response.ReasonPhrase;

				return null;
			}
			catch (HttpRequestException e) { return e.Message; }
			catch (JsonException e) { return e.Message; }
		}

		public static async Task<(TResponse? Response, string? Error)> PatchAsync<TRequest, TResponse>(string url, TRequest request)
		where TRequest : class
		where TResponse : class
		{
			try
			{
				using HttpResponseMessage response = await _client.PatchAsJsonAsync(url, request);

				if (!response.IsSuccessStatusCode)
					return (null, response.StatusCode.ToString() + ": " + response.ReasonPhrase);

				TResponse? obj = await response.Content.ReadFromJsonAsync<TResponse>();

				if (obj is null)
					return (null, "Response is null.");

				return (obj, null);
			}
			catch (HttpRequestException e) { return (null, e.Message); }
			catch (JsonException e) { return (null, e.Message); }
		}

		public static async Task<string?> PatchAsync<TRequest>(string url, TRequest request)
		where TRequest : class
		{
			try
			{
				using HttpResponseMessage response = await _client.PatchAsJsonAsync(url, request);

				if (!response.IsSuccessStatusCode)
					return response.StatusCode.ToString() + ": " + response.ReasonPhrase;

				return null;
			}
			catch (HttpRequestException e) { return e.Message; }
			catch (JsonException e) { return e.Message; }
		}

		public static async Task<(TResponse? Response, string? Error)> DeleteAsync<TResponse>(string url)
		where TResponse : class
		{
			try
			{
				using HttpResponseMessage response = await _client.DeleteAsync(url);

				if (!response.IsSuccessStatusCode)
					return (null, response.StatusCode.ToString() + ": " + response.ReasonPhrase);

				TResponse? obj = await response.Content.ReadFromJsonAsync<TResponse>();

				if (obj is null)
					return (null, "Response is null.");

				return (obj, null);
			}
			catch (HttpRequestException e) { return (null, e.Message); }
			catch (JsonException e) { return (null, e.Message); }
		}

		public static async Task<string?> DeleteAsync(string url)
		{
			try
			{
				using HttpResponseMessage response = await _client.DeleteAsync(url);

				if (!response.IsSuccessStatusCode)
					return response.StatusCode.ToString() + ": " + response.ReasonPhrase;

				return null;
			}
			catch (HttpRequestException e) { return e.Message; }
			catch (JsonException e) { return e.Message; }
		}


		public static async Task<string?> DownloadAsync(string url, string destinationPath, long maxBytes = 104857600)
		{
			try
			{
				using HttpResponseMessage response = await _client.GetAsync(url,
					HttpCompletionOption.ResponseHeadersRead);

				if (!response.IsSuccessStatusCode)
					return $"{response.StatusCode}: {response.ReasonPhrase}";

				if (response.Content.Headers.ContentLength is long length && length > maxBytes)
					return $"Размер архива превышает допустимый лимит ({maxBytes} байт).";

				string? directory = Path.GetDirectoryName(destinationPath);

				if (directory is not null && !Directory.Exists(directory))
					Directory.CreateDirectory(directory);

				await using Stream source =
					await response.Content.ReadAsStreamAsync();

				await using FileStream destination = new(
					Path.Combine(destinationPath),
					FileMode.Create,
					FileAccess.Write,
					FileShare.None,
					81920,
					useAsync: true);

				byte[] buffer = new byte[81920];
				long total = 0;
				int read;
				while ((read = await source.ReadAsync(buffer)) > 0)
				{
					total += read;
					if (total > maxBytes)
						return $"Размер архива превышает допустимый лимит ({maxBytes} байт).";
					await destination.WriteAsync(buffer.AsMemory(0, read));
				}

				return null;
			}
			catch (Exception e) when (e is HttpRequestException or IOException)
			{
				return e.Message;
			}
		}

		public static async Task<string?> UploadAsync(string url, Stream fileStream)
		{
			try
			{
				using StreamContent content = new(fileStream);

				content.Headers.ContentType =
					new System.Net.Http.Headers.MediaTypeHeaderValue("application/zip");

				using HttpResponseMessage response = await _client.PostAsync(url, content);

				if (!response.IsSuccessStatusCode)
					return $"{response.StatusCode}: {response.ReasonPhrase}";

				return null;
			}
			catch (HttpRequestException e)
			{
				return e.Message;
			}
		}

		public static void SaveCookies()
		{
			CookieCollection cookies = _cookieContainer.GetCookies(_client.BaseAddress);

			string json = JsonSerializer.Serialize(cookies.ToList(), new JsonSerializerOptions { WriteIndented = true });
			File.WriteAllText(_cookiesPath, json);
		}

		public static void LoadCookies()
		{
			if (!File.Exists(_cookiesPath))
				return;

			try
			{
				string json = File.ReadAllText(_cookiesPath);
				List<Cookie> cookies = JsonSerializer.Deserialize<List<Cookie>>(json);

				if (cookies is not null)
					foreach (Cookie cookie in cookies)
						if (!cookie.Expired)
							_cookieContainer.Add(_client.BaseAddress, cookie);
			}
			catch (Exception e) when (e is JsonException or IOException)
			{
				MessageBox.Show($"Не удалось загрузить информацию об аккаунте: {e.Message}", "Ошибка", MessageBoxButton.OK,
					MessageBoxImage.Error);
			}
		}
	}
}
