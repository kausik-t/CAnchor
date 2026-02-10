using Microsoft.EntityFrameworkCore;
//using Team_CAnchor.API.Data;
using Team_CAnchor.Models;
using Team_CAnchor.Models.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Fix for UseSqlServer error
builder.Services.AddDbContext<FrieghtManagementContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// --- PASTE THE SERVICE CODE HERE ---
builder.Services.AddCors(options => {
    options.AddPolicy("AllowMVC", p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
// -----------------------------------

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// --- PASTE THE MIDDLEWARE CODE HERE ---
// It must come AFTER UseRouting (implied) and BEFORE UseAuthorization
app.UseCors("AllowMVC");
// --------------------------------------

app.UseAuthorization();

app.MapControllers();

app.Run();