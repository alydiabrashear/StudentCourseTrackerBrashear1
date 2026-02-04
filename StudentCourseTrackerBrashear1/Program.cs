using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// decide listen URL(s) and ensure clean format
var envUrls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
var defaultUrl = "http://0.0.0.0:5000";
var listenUrl = (envUrls ?? builder.Configuration["ASPNETCORE_URLS"] ?? defaultUrl).Trim();

// support multiple urls separated by ';'
builder.WebHost.UseUrls(listenUrl);

// connection string (consider moving to configuration / secrets)
   var connectionString = "Server=essql1.walton.uark.edu;Database=ISYS43603_Spring2026_ab126_db;User ID=ab126;Password=ISYSPass100180077!";

builder.Services.AddDbContext<SchoolContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Serve static files for the UI
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI();

// Instructors
app.MapGet("/instructors", async (SchoolContext db) =>
    await db.Instructors.AsNoTracking().ToListAsync());

app.MapPost("/instructors", async (InstructorCreateDto dto, SchoolContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name))
        return Results.BadRequest("Name is required.");

    var inst = new Instructor { Name = dto.Name };
    db.Instructors.Add(inst);
    await db.SaveChangesAsync();
    return Results.Created($"/instructors/{inst.InstId}", inst);
});

app.MapPut("/instructors/{id:int}", async (int id, InstructorUpdateDto dto, SchoolContext db) =>
{
    var inst = await db.Instructors.FindAsync(id);
    if (inst == null) return Results.NotFound();
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest("Name is required.");
    inst.Name = dto.Name;
    await db.SaveChangesAsync();
    return Results.Ok(inst);
});

// Students
app.MapGet("/students", async (SchoolContext db) =>
    await db.Students.AsNoTracking().ToListAsync());

app.MapPost("/students", async (StudentCreateDto dto, SchoolContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest("Name is required.");
    var s = new Student
    {
        Name = dto.Name,
        Major = dto.Major,
        GradeLvl = dto.GradeLvl,
        Age = dto.Age
    };
    db.Students.Add(s);
    await db.SaveChangesAsync();
    return Results.Created($"/students/{s.StudentId}", s);
});

app.MapPut("/students/{id:int}", async (int id, StudentUpdateDto dto, SchoolContext db) =>
{
    var s = await db.Students.FindAsync(id);
    if (s == null) return Results.NotFound();
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest("Name is required.");
    s.Name = dto.Name;
    s.Major = dto.Major;
    s.GradeLvl = dto.GradeLvl;
    s.Age = dto.Age;
    await db.SaveChangesAsync();
    return Results.Ok(s);
});

// Classes
app.MapGet("/classes", async (SchoolContext db) =>
    await db.Classes
        .Include(c => c.Instructor)
        .AsNoTracking()
        .Select(c => new ClassDto
        {
            ClassId = c.ClassId,
            MtgTime = c.MtgTime,
            Room = c.Room,
            InstId = c.InstId,
            InstructorName = c.Instructor != null ? c.Instructor.Name : null
        }).ToListAsync());

app.MapPost("/classes", async (ClassCreateDto dto, SchoolContext db) =>
{
    if (dto.InstId <= 0) return Results.BadRequest("InstId is required.");
    var inst = await db.Instructors.FindAsync(dto.InstId);
    if (inst == null) return Results.BadRequest("Instructor not found.");

    var c = new Class
    {
        MtgTime = dto.MtgTime,
        Room = dto.Room,
        InstId = dto.InstId
    };
    db.Classes.Add(c);
    await db.SaveChangesAsync();
    // return the created class with instructor name loaded
    await db.Entry(c).Reference(x => x.Instructor).LoadAsync();
    var dtoOut = new ClassDto
    {
        ClassId = c.ClassId,
        MtgTime = c.MtgTime,
        Room = c.Room,
        InstId = c.InstId,
        InstructorName = c.Instructor?.Name
    };
    return Results.Created($"/classes/{c.ClassId}", dtoOut);
});

app.MapPut("/classes/{id:int}", async (int id, ClassUpdateDto dto, SchoolContext db) =>
{
    var c = await db.Classes.FindAsync(id);
    if (c == null) return Results.NotFound();
    if (dto.InstId > 0)
    {
        var inst = await db.Instructors.FindAsync(dto.InstId);
        if (inst == null) return Results.BadRequest("Instructor not found.");
        c.InstId = dto.InstId;
    }
    if (!string.IsNullOrEmpty(dto.MtgTime)) c.MtgTime = dto.MtgTime;
    if (!string.IsNullOrEmpty(dto.Room)) c.Room = dto.Room;
    await db.SaveChangesAsync();
    await db.Entry(c).Reference(x => x.Instructor).LoadAsync();
    var dtoOut = new ClassDto
    {
        ClassId = c.ClassId,
        MtgTime = c.MtgTime,
        Room = c.Room,
        InstId = c.InstId,
        InstructorName = c.Instructor?.Name
    };
    return Results.Ok(dtoOut);
});

// fallback to index.html for SPA routing
app.MapFallbackToFile("index.html");

app.Run();

#region DbContext and Models
public class SchoolContext : DbContext
{
    public SchoolContext(DbContextOptions<SchoolContext> options) : base(options) { }

    public DbSet<Instructor> Instructors => Set<Instructor>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Class> Classes => Set<Class>();
    public DbSet<Enroll> Enrolls => Set<Enroll>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // INSTRUCTOR
        modelBuilder.Entity<Instructor>(entity =>
        {
            entity.ToTable("INSTRUCTOR");
            entity.HasKey(e => e.InstId).HasName("PK_INSTRUCTOR");
            entity.Property(e => e.InstId).HasColumnName("INST_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.Name).HasColumnName("NAME").HasMaxLength(200);
        });

        // STUDENT
        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("STUDENT");
            entity.HasKey(e => e.StudentId).HasName("PK_STUDENT");
            entity.Property(e => e.StudentId).HasColumnName("STUDENT_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.Name).HasColumnName("NAME").HasMaxLength(200);
            entity.Property(e => e.Major).HasColumnName("MAJOR").HasMaxLength(100);
            entity.Property(e => e.GradeLvl).HasColumnName("GRADE_LVL").HasMaxLength(50);
            entity.Property(e => e.Age).HasColumnName("AGE");
        });

        // CLASS
        modelBuilder.Entity<Class>(entity =>
        {
            entity.ToTable("CLASS");
            entity.HasKey(e => e.ClassId).HasName("PK_CLASS");
            entity.Property(e => e.ClassId).HasColumnName("CLASS_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.MtgTime).HasColumnName("MTG_TIME").HasMaxLength(100);
            entity.Property(e => e.InstId).HasColumnName("INST_ID");
            entity.Property(e => e.Room).HasColumnName("ROOM").HasMaxLength(50);

            entity.HasOne(e => e.Instructor)
                  .WithMany(i => i.Classes)
                  .HasForeignKey(e => e.InstId)
                  .HasConstraintName("FK_CLASS_INSTRUCTOR")
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ENROLL
        modelBuilder.Entity<Enroll>(entity =>
        {
            entity.ToTable("ENROLL");
            entity.HasKey(e => e.EnrollId).HasName("PK_ENROLL");
            entity.Property(e => e.EnrollId).HasColumnName("ENROLL_ID").ValueGeneratedOnAdd();
            entity.Property(e => e.ClassId).HasColumnName("CLASS_ID");
            entity.Property(e => e.StudentId).HasColumnName("STUDENT_ID");

            entity.HasOne(e => e.Class)
                  .WithMany(c => c.Enrolls)
                  .HasForeignKey(e => e.ClassId)
                  .HasConstraintName("FK_ENROLL_CLASS")
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Student)
                  .WithMany(s => s.Enrolls)
                  .HasForeignKey(e => e.StudentId)
                  .HasConstraintName("FK_ENROLL_STUDENT")
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

[Table("INSTRUCTOR")]
public class Instructor
{
    [Key]
    [Column("INST_ID")]
    public int InstId { get; set; }

    [Column("NAME")]
    public string? Name { get; set; }

    public List<Class> Classes { get; set; } = new();
}

[Table("STUDENT")]
public class Student
{
    [Key]
    [Column("STUDENT_ID")]
    public int StudentId { get; set; }

    [Column("NAME")]
    public string? Name { get; set; }

    [Column("MAJOR")]
    public string? Major { get; set; }

    [Column("GRADE_LVL")]
    public string? GradeLvl { get; set; }

    [Column("AGE")]
    public int Age { get; set; }

    public List<Enroll> Enrolls { get; set; } = new();
}

[Table("CLASS")]
public class Class
{
    [Key]
    [Column("CLASS_ID")]
    public int ClassId { get; set; }

    [Column("MTG_TIME")]
    public string? MtgTime { get; set; }

    [Column("INST_ID")]
    public int InstId { get; set; }

    [Column("ROOM")]
    public string? Room { get; set; }

    public Instructor? Instructor { get; set; }

    public List<Enroll> Enrolls { get; set; } = new();
}

[Table("ENROLL")]
public class Enroll
{
    [Key]
    [Column("ENROLL_ID")]
    public int EnrollId { get; set; }

    [Column("CLASS_ID")]
    public int ClassId { get; set; }

    [Column("STUDENT_ID")]
    public int StudentId { get; set; }

    public Class? Class { get; set; }
    public Student? Student { get; set; }
}
#endregion

#region DTOs
public record InstructorCreateDto(string Name);
public record InstructorUpdateDto(string Name);

public record StudentCreateDto(string Name, string? Major, string? GradeLvl, int Age);
public record StudentUpdateDto(string Name, string? Major, string? GradeLvl, int Age);

public record ClassDto
{
    public int ClassId { get; init; }
    public string? MtgTime { get; init; }
    public string? Room { get; init; }
    public int InstId { get; init; }
    public string? InstructorName { get; init; }
}
public record ClassCreateDto(string MtgTime, string Room, int InstId);
public record ClassUpdateDto(string? MtgTime, string? Room, int InstId = 0);
#endregion