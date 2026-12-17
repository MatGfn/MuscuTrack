using MuscuTrack.Models;

namespace MuscuTrack.Selectors
{
    // Chooses the template of each day of the Program list.
    // The three templates are set in XAML (ProgramPage resources).
    public class ProgramDayTemplateSelector : DataTemplateSelector
    {
        public DataTemplate? SessionTemplate { get; set; }
        public DataTemplate? TodayTemplate { get; set; }
        public DataTemplate? RestTemplate { get; set; }

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            var day = (ProgramDayItem)item;
            if (day.IsRest)
                return RestTemplate!;
            return day.IsToday ? TodayTemplate! : SessionTemplate!;
        }
    }
}
