using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Stroke.Scaffold;

public partial class StrokeDbContext : DbContext
{
    //public StrokeDbContext(DbContextOptions<StrokeDbContext> options)
    //    : base(options)
    //{
    //}

    public virtual DbSet<Pinyin> Pinyins { get; set; }


    public virtual DbSet<cedict> cedicts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
