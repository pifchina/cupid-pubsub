var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddSingleton<cupid_pubsub.Registry.IPersonRegistry, cupid_pubsub.Registry.PersonRegistry>();
builder.Services.AddSingleton<cupid_pubsub.Services.ICupidLetterSender, cupid_pubsub.Services.CupidLetterSender>();
builder.Services.AddHostedService<cupid_pubsub.Services.CupidHostedService>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.MapHub<cupid_pubsub.Hubs.CupidHub>("/cupidHub");

app.Run();
