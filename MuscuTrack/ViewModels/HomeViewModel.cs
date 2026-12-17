using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Text;
using MuscuTrack.Models;

namespace MuscuTrack.ViewModels
{
    public partial class HomeViewModel : ObservableObject
    {
        public ObservableCollection<WeekDay> Days { get; } = new();

        public HomeViewModel()
        {
            var today = DateTime.Today;
            int offset = ((int)today.DayOfWeek + 6 ) % 7 ;
            var monday = today.AddDays(-offset);
            string letters = "LMMJVSD";

            for(int i = 0; i < 7; i++)
            {
                var date = monday.AddDays(i);
                
                var day = new WeekDay
                {
                    Date = date,
                    Letter = letters[i].ToString(),
                    IsToday = date == today
                };

                Days.Add(day);
            }
        }
    }
}
