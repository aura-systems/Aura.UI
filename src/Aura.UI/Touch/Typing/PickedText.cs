// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The numbers of a time, of a date and of a length of time: how far each goes, and the text
    /// they are read from and written as ("07:05", "26/12/2026", "5:00", "1:30:00").
    /// </summary>
    internal static class PickedText
    {
        /// <summary>The years a date can be of.</summary>
        public const int FirstYear = 2000;
        public const int LastYear = 2099;

        private const int Months = 12;
        private const int LastHour = 23;
        private const int LastMinute = 59;

        // The places of a date's numbers.
        private const int Day = 0;
        private const int Month = 1;
        private const int Year = 2;

        /// <summary>How many numbers there are to pick: none for what is not made of numbers that each have a last one.</summary>
        public static int CountOf(FieldKeys keys)
        {
            return keys switch
            {
                FieldKeys.Time => 2,
                FieldKeys.Date or FieldKeys.Duration => 3,
                _ => 0
            };
        }

        /// <summary>The first a number can be.</summary>
        public static int FirstOf(FieldKeys keys, int place)
        {
            return keys != FieldKeys.Date ? 0 : place == Year ? FirstYear : 1;
        }

        /// <summary>The last a number can be, which for a day depends on its month and its year.</summary>
        public static int LastOf(FieldKeys keys, int place, int[] numbers)
        {
            if (keys != FieldKeys.Date)
            {
                return place == 0 ? LastHour : LastMinute;
            }

            return place switch
            {
                Day => DateTime.DaysInMonth(numbers[Year], numbers[Month]),
                Month => Months,
                _ => LastYear
            };
        }

        /// <summary>
        /// Reads the numbers of a text. One the text does not have, or that goes too far, is as near
        /// as it can be. The hours of a length of time can be left out.
        /// </summary>
        public static int[] Read(FieldKeys keys, string text)
        {
            int[] numbers = new int[CountOf(keys)];
            string[] parts = text.Split(keys == FieldKeys.Date ? '/' : ':');
            int missing = keys == FieldKeys.Duration ? Math.Max(0, numbers.Length - parts.Length) : 0;

            // The day last, whose month and year are then known.
            for (int place = numbers.Length - 1; place >= 0; place--)
            {
                int part = place - missing;
                int number = part >= 0 && part < parts.Length && int.TryParse(parts[part], out int read) ? read : 0;
                numbers[place] = Math.Clamp(number, FirstOf(keys, place), LastOf(keys, place, numbers));
            }

            return numbers;
        }

        /// <summary>Writes the numbers as a text. A length of time of nothing is no text.</summary>
        public static string Write(FieldKeys keys, int[] numbers)
        {
            switch (keys)
            {
                case FieldKeys.Time:
                    return $"{Number(numbers[0])}:{Number(numbers[1])}";
                case FieldKeys.Date:
                    return $"{Number(numbers[Day])}/{Number(numbers[Month])}/{Number(numbers[Year])}";
            }

            string rest = $"{Number(numbers[2])}";
            if (numbers[0] > 0)
            {
                return $"{numbers[0]}:{Number(numbers[1])}:{rest}";
            }

            return numbers[1] == 0 && numbers[2] == 0 ? string.Empty : $"{numbers[1]}:{rest}";
        }

        /// <summary>A number of two digits, or of the four a year has.</summary>
        public static string Number(int number)
        {
            return number < 10 ? $"0{number}" : number.ToString();
        }
    }
}
