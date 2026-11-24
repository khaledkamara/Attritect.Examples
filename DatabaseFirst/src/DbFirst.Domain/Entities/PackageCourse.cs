using System;
using System.Collections.Generic;

namespace DbFirst.Domain.Entities;

public partial class PackageCourse
{
    public int Id { get; set; }

    public int PackageId { get; set; }

    public int CourseId { get; set; }

    public int Seats { get; set; }

    public virtual Course Course { get; set; } = null!;

    public virtual Package Package { get; set; } = null!;
}
