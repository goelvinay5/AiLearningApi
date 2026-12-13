using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Repositories;
using AiLearningApi.Application.Abstraction.Services;
using AiLearningApi.Application.Services;
using AiLearningApi.Infrastructure.Persistence;
using AiLearningApi.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Read Groq configuration
var groqUrl = builder.Configuration["Groq:Endpoint"]
    ?? throw new InvalidOperationException("Groq endpoint is missing.");

var groqModel = builder.Configuration["Groq:ChatModel"]
    ?? throw new InvalidOperationException("Groq model is missing.");

var groqApiKey = builder.Configuration["Groq:ApiKey"]
    ?? throw new InvalidOperationException("Groq API key is missing.");

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularApp", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
// Register the AI client
builder.Services.AddSingleton<IChatClient>(_ =>
{
    var openAIClient = new OpenAIClient(
        new ApiKeyCredential(groqApiKey),
        new OpenAIClientOptions
        {
            Endpoint = new Uri(groqUrl)
        });

    return openAIClient
        .GetChatClient(groqModel)
        .AsIChatClient().AsBuilder().UseFunctionInvocation().Build();
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Database connection string 'DefaultConnection' is missing.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseMySQL(connectionString);
    options.LogTo(Console.WriteLine, LogLevel.Information);
    options.EnableDetailedErrors();
});

var approvalStoragePath = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["ApprovalStorage:Directory"] ?? "App_Data/Approvals");
builder.Services.AddSingleton<IApprovalStore>(_ => new FileApprovalStore(approvalStoragePath));

var inventoryStoragePath = Path.Combine(builder.Environment.ContentRootPath, builder.Configuration["InventoryStorage:Directory"] ?? "App_Data/Inventory");
builder.Services.AddSingleton<IInventoryRepository>(_ => new InventoryRepository(inventoryStoragePath));

builder.Services.AddTransient<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IApprovalService, ApprovalService>();
builder.Services.AddScoped<IConversationRepository, ConversationRepository>();

var app = builder.Build();


app.UseHttpsRedirection();
app.UseCors("AngularApp");
app.UseAuthorization();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.MapControllers();

app.Run();