using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Text;
using System.Windows;

using LibGit2Sharp;

namespace Client
{
	public static class Engine
	{
		private static readonly string _repository = ConfigurationManager.AppSettings["Repository"]
			?? throw new ArgumentException("Нет URL репозитория в конфигурации.");

		public const string EnginePath = "Flat-Engine";

		public static void Pull()
		{
			try
			{
				string workDir = Path.Combine(AppContext.BaseDirectory, EnginePath);
				string gitDir = Path.Combine(workDir, ".git");

				if (!Directory.Exists(workDir) || !Repository.IsValid(workDir))
				{
					if (Directory.Exists(workDir))
						Directory.Delete(workDir, recursive: true);

					Repository.Clone(_repository, workDir, new CloneOptions
					{
						BranchName = "main",
						Checkout = true
					});

					return;
				}

				using Repository repository = new(workDir);

				Remote? remote = repository.Network.Remotes["origin"];

				if (remote is null)
					throw new InvalidOperationException("В репозитории нет remote 'origin'.");

				IEnumerable<string> refSpecs = remote.FetchRefSpecs.Select(refSpec => refSpec.Specification);

				Commands.Fetch(repository, remote.Name, refSpecs, new FetchOptions(), null);

				Branch? trackedBranch = repository.Head.TrackedBranch;

				if (trackedBranch is null)
					throw new InvalidOperationException("Текущая ветка не отслеживает удалённую.");

				MergeResult result = repository.Merge(trackedBranch, new Signature(
					"Flat-Engine", "engine@local", DateTimeOffset.Now), new MergeOptions
					{
						FastForwardStrategy = FastForwardStrategy.Default
					});

				if (result.Status == MergeStatus.Conflicts)
					throw new InvalidOperationException("Ошибка слияния репозитория: конфликты в файлах.");
			}
			catch (Exception e) when (e is IOException or UnauthorizedAccessException or LibGit2SharpException
				or InvalidOperationException)
			{
				MessageBox.Show(e.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
			}
		}
	}
}
