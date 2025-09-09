using APIContatos.Data;
using APIContatos.Utils;
using Azure.Data.Tables;
using Bogus.DataSets;
using Scalar.AspNetCore;
using Testcontainers.Azurite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

Console.WriteLine("***** Iniciando testes com Testcontainers + Azure Table Storage *****");
CommandLineHelper.Execute("docker container ls",
    "Containers antes da execucao do Testcontainers...");

var azuriteContainer = new AzuriteBuilder()
  .WithImage("mcr.microsoft.com/azure-storage/azurite:3.34.0")
  .Build();
await azuriteContainer.StartAsync();

CommandLineHelper.Execute("docker container ls",
    "Containers apos execucao do Testcontainers...");

var connectionStringTableStorage = azuriteContainer.GetConnectionString();
const string tableName = "Contatos";

Console.WriteLine($"Connection String = {connectionStringTableStorage}");
Console.WriteLine($"Table Endpoint = {azuriteContainer.GetTableEndpoint()}");
Console.WriteLine($"Table a ser utilizada nos testes = {tableName}");

var tableClient = new TableClient(connectionStringTableStorage, tableName);
tableClient.CreateIfNotExists();
Console.WriteLine($"Table {tableName} criada com sucesso!");
Console.WriteLine();

builder.Services.AddSingleton(azuriteContainer);
builder.Services.AddScoped<ContatosRepository>();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.Title = "API de Cadastramento de Pessoas";
    options.Theme = ScalarTheme.BluePlanet;
    options.DarkMode = true;
});

app.MapGet("/contatos", (ContatosRepository repository) =>
{
    var contatos = repository.GetAll();
    app.Logger.LogInformation($"Retornando {contatos.Count()} contatos...");
    return contatos;
});

app.MapGet("/contatos/fake", (ContatosRepository repository) =>
{
    var addressDataSet = new Address("pt_BR");
    var namesDataSet = new Name("pt_BR");
    var companyDataSet = new Company("pt_BR");
    var contato = new ContatoEntity
    {
        PartitionKey = addressDataSet.StateAbbr(),
        RowKey = Guid.NewGuid().ToString(),
        Nome = namesDataSet.FullName(),
        Empresa = companyDataSet.CompanyName()
    };
    repository.Insert(contato);
    app.Logger.LogInformation(
        $"Inserindo novo contato {contato.PartitionKey} - {contato.RowKey} - {contato.Nome}");

    return Results.Created();
})
.Produces(StatusCodes.Status201Created);

app.Run();