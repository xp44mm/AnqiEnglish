using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Stroke.Scaffold;

[Table("Pinyin")]
public partial class Pinyin
{
    [Key]
    public string Letter { get; set; } = null!;

    public string Characters { get; set; } = null!;
}
