namespace Database
{
	using System;
	using System.Collections.Generic;
	using System.Text;

	public class DatabaseException : Exception
	{
		internal DatabaseException() { }

		internal DatabaseException(string message)
			: base(message) { }

		internal DatabaseException(string message, Exception? innerException)
			: base(message, innerException) { }
	}

	public class DatabaseQueryException : DatabaseException
	{
		internal DatabaseQueryException() { }

		internal DatabaseQueryException(string message)
			: base(message) { }

		internal DatabaseQueryException(string message, Exception? innerException)
			: base(message, innerException) { }
	}

	public class DatabaseRepositoryException : DatabaseException
	{
		internal DatabaseRepositoryException() { }

		internal DatabaseRepositoryException(string message)
			: base(message) { }

		internal DatabaseRepositoryException(string message, Exception? innerException)
			: base(message, innerException) { }
	}
}