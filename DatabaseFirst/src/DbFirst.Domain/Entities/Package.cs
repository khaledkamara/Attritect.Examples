using System;
using System.Collections.Generic;

namespace DbFirst.Domain.Entities;

public partial class Package
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<PackageCourse> PackageCourses { get; set; } = new List<PackageCourse>();
}
