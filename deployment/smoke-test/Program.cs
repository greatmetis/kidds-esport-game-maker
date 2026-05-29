using Dapper;
using GameMaker.Data;

var connectionString = args.Length > 0
    ? args[0]
    : throw new InvalidOperationException("Pass the SQL Server connection string as the first argument.");

var factory = new DbConnectionFactory(connectionString);
if (!factory.TryConnect(out var message))
{
    Console.Error.WriteLine(message);
    return 1;
}

Console.WriteLine(message);

var helper = new DbHelper(factory);
await helper.InitialiseDatabaseAsync();

await using var connection = factory.GetConnection();
await connection.OpenAsync();

var teamCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Teams;");
var eventCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Events;");
var gameCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Games;");
var resultCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM Results;");

Console.WriteLine($"Teams: {teamCount}");
Console.WriteLine($"Events: {eventCount}");
Console.WriteLine($"Games: {gameCount}");
Console.WriteLine($"Results: {resultCount}");

return 0;
