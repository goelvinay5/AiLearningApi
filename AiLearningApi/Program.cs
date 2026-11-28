using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Services;
using AiLearningApi.Application.Services;
using AiLearningApi.Infrastructure.Persistence;
using Microsoft.Extensions.AI;
using OpenAI;
using System.ClientModel;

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
builder.Services.AddScoped<ApplicationDbContext>();
builder.Services.AddTransient<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IChatService, ChatService>();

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