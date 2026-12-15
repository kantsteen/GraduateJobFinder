using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using GraduateJobFinder.Data;
using GraduateJobFinder.Models;
using GraduateJobFinder.Dtos;
using Microsoft.AspNetCore.Http.HttpResults;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
// if (builder.Environment.IsDevelopment())
// {
builder.Services.AddDbContext<GraduateJobFinderContext>(options =>
options.UseSqlite(builder.Configuration.GetConnectionString("GraduateJobFinderContext") ?? throw new InvalidOperationException("Connection string 'GraduateJobFinderContext' not found.")));
// }
// else
// {
//     builder.Services.AddDbContext<GraduateJobFinderContext>(options =>
//     options.UseSqlServer(builder.Configuration.GetConnectionString("ProductionGraduateJobFinderContext") ?? throw new InvalidOperationException("Connection string 'GraduateJobFinderContext' not found.")));

// }

builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    SeedData.Initialize(services);
}

// Adds middleware to the WebApplication
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Adds middleware to the WebApplication
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

// Maps endpoints 
app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();
app.MapOpenApi();

app.MapGet("/api/jobpostings/{id:int}", async Task<Results<Ok<JobPostingDto>, NotFound>> (int id, GraduateJobFinderContext db) =>
{
    var posting = await db.JobPosting
                        .Where(j => j.Id == id)
                        .Select(j => new JobPostingDto(
                            j.Id,
                            j.CompanyName,
                            j.Title,
                            j.Description,
                            j.Location,
                            j.Date,
                            j.URL,
                            j.ProgrammingLanguages.Select(p => new JobPostingLanguageDto(p.Name)).ToList()))
                                .FirstOrDefaultAsync();

    if (posting == null)
    {
        return TypedResults.NotFound();
    }


    return TypedResults.Ok(posting);
});


app.MapGet("/api/jobpostings", async (string[]? language, GraduateJobFinderContext db) =>
{
    IQueryable<JobPosting> query = db.JobPosting;
    
    if (language != null && language.Length > 0)
    {
        language = language.Select(l => l.ToLower()).ToArray();

        query = query.Where(j => j.ProgrammingLanguages.Any(postingLanguage => language.Contains(postingLanguage.Name)));
    }
    
    var postings = await query
                        .Select(j => new JobPostingDto(
                            j.Id, 
                            j.CompanyName, 
                            j.Title, 
                            j.Description, 
                            j.Location, 
                            j.Date, 
                            j.URL, 
                            j.ProgrammingLanguages.Select(p => new JobPostingLanguageDto(p.Name)).ToList())).ToListAsync();


    return TypedResults.Ok(postings);
});

app.MapGet("/api/programminglanguages", async (GraduateJobFinderContext db) =>
{
    var languages = await db.ProgrammingLanguage.OrderBy(l => l.Name).Select(l => new ProgrammingLanguageDto(l.Id, l.Name)).ToListAsync();

    return TypedResults.Ok(languages);
});


app.Run();