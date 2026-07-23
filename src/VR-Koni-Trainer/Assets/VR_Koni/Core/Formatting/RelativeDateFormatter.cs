using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace VR_Koni.Core.Formatting
{
    public static class RelativeDateFormatter
    {
        private static readonly Regex PlaceholderRegex = new(
            @"\{(?<relativeDate>(?:\d+[ymwd]/?)+)\}",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );

        private static readonly Regex DatePartRegex = new(
            @"(?<amount>\d+)(?<unit>[ymwd])",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );

        public static string ReplaceRelativeDates(
            string text,
            CultureInfo culture,
            DateTime? today = null
        )
        {
            if (string.IsNullOrEmpty(text))
                return text;

            DateTime referenceDate = (today ?? DateTime.Today).Date;

            return PlaceholderRegex.Replace(
                text,
                match => ReplacePlaceholder(match, referenceDate, culture)
            );
        }

        private static string ReplacePlaceholder(
            Match placeholderMatch,
            DateTime referenceDate,
            CultureInfo culture
        )
        {
            string relativeDate =
                placeholderMatch.Groups["relativeDate"].Value;

            DateTime calculatedDate = referenceDate;

            int years = 0;
            int months = 0;
            int weeks = 0;
            int days = 0;

            foreach (Match datePart in DatePartRegex.Matches(relativeDate))
            {
                if (!int.TryParse(
                        datePart.Groups["amount"].Value,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int amount
                    ))
                    continue;

                switch (datePart.Groups["unit"].Value.ToLowerInvariant())
                {
                    case "y":
                        years += amount;
                        calculatedDate = calculatedDate.AddYears(-amount);
                        break;

                    case "m":
                        months += amount;
                        calculatedDate = calculatedDate.AddMonths(-amount);
                        break;

                    case "w":
                        weeks += amount;
                        calculatedDate = calculatedDate.AddDays(-(amount * 7));
                        break;

                    case "d":
                        days += amount;
                        calculatedDate = calculatedDate.AddDays(-amount);
                        break;
                }
            }

            return FormatDate(
                calculatedDate,
                years,
                months,
                weeks,
                days,
                culture
            );
        }

        private static string FormatDate(
            DateTime date,
            int years,
            int months,
            int weeks,
            int days,
            CultureInfo culture
        )
        {
            if (years > 0 && months == 0 && weeks == 0 && days == 0)
                return date.ToString("yyyy", culture);

            if ((years > 0 || months > 0) && weeks == 0 && days == 0)
                return date.ToString("MM/yy", culture);

            return date.ToString("d", culture);
        }
    }
}
