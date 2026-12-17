using System;
using System.Collections.Generic;
using System.Text;

namespace MuscuTrack.Models
{
    public class WeekDay
    {
        public string Letter { get; set; } = "";
        public DateTime Date { get; set; }
        public bool IsToday { get; set; }
        public DayStatus Status { get; set; }
    }
}
