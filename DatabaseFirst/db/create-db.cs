#:package Microsoft.Data.Sqlite
#:property PublishAot=false

// Creates a SQLite database from a SQL script (a .NET 10 file-based app, run with `dotnet run`).
// Usage: dotnet run db/create-db.cs -- <script.sql> <database.db>
using Microsoft.Data.Sqlite;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: dotnet run create-db.cs -- <script.sql> <database.db>");
    return 1;
}

var (script, databasePath) = (args[0], args[1]);
if (File.Exists(databasePath))
    File.Delete(databasePath);

using var connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
connection.Open();
using var command = connection.CreateCommand();
command.CommandText = File.ReadAllText(script);
command.ExecuteNonQuery();

Console.WriteLine($"Created {databasePath} from {script}");
return 0;
