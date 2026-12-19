using System;

namespace pis1
{
    public class Rate
    {
        public string From { get; set; }
        public string To { get; set; }
        public double Course { get; set; }
        public DateTime Date { get; set; }
        public bool IsActive { get; set; }

        public Rate(string v1, string v2, double course, DateTime date,
                    bool isActive = true)
        {
            From = v1.Trim().ToUpperInvariant();
            To = v2.Trim().ToUpperInvariant();
            Course = course;
            Date = date;
            IsActive = isActive;
        }

        public virtual string toString()
        {
            string status = IsActive ? "" : " [НЕАКТИВЕН]";
            return $"[ЦБ] Курс {From} к {To} = {Course} на {Date:yyyy.MM.dd}{status}";
        }

        public bool Matches(string from, string to)
        {
            return From.ToUpper() == from.ToUpper()
                && To.ToUpper() == to.ToUpper();
        }

        public virtual double Convert(double amount, string from, string to)
        {
            from = from.Trim().ToUpperInvariant();
            to = to.Trim().ToUpperInvariant();

            if (From == from && To == to)
                return amount / Course;

            if (From == to && To == from)
                return amount * Course;

            throw new Exception($"Курс {From}->{To} не подходит для {from}->{to}");
        }
    }
}