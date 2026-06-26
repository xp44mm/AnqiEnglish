using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Stroke.Scaffold;

[Keyless]
[Table("cedict")]
public partial class cedict
{
    public string? traditional { get; set; }

    public string? simplified { get; set; }

    public string? pinyin { get; set; }

    public string? definition { get; set; }
}
