    using System.Globalization;
    using System.Net.Http.Headers;
    using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Telegram.Bot.Types;

    public class BotService
    {
        Dictionary<long, HaircutRequest> notFullInfo = new Dictionary<long, HaircutRequest>();
        Dictionary<long, Stages> _stages = new Dictionary<long, Stages>();
        private readonly WorkSchedule _schedule;
        List<string> _masters = new List<string>();
        TimeSpan _duraction = new();
        List<Booking> _bookings = new();    
        Booking booking = new();

        int count = 0;
        public BotService(WorkSchedule schedule)
        {
            _schedule = schedule;
        }

        public string HandleMessage(long chatId, string text)
        {
            if (text == "Отмена")
            {
                _stages[chatId] = Stages.Menu;
                notFullInfo.Remove(chatId);

                return "Возвращаю вас в главное меню!";
            }

            if (!_stages.ContainsKey(chatId))
            {
                _stages[chatId] = Stages.Menu;
            }

            switch(_stages[chatId])
            {
                case Stages.Menu :
                switch(text)
                {
                    case "Оставить заявку" :
                    notFullInfo[chatId] = new HaircutRequest {ChatId = chatId};
                    _stages[chatId] = Stages.Service;
                    return "Выберите услугу: \n Стрижка\n Борода\n Стрижка + Борода";

                    case "Наши услуги и цены: " :
                    return notFullInfo[chatId].Service("Стрижка", 30m, "45 мин");
                    
                    case "Контакты: " :
                    return "Ул. Аэродромная, 123A\n +375112233344";

                    default :
                    return "Здравствуйте, выберете пункт меню!";
                }

                case Stages.Service :
                switch (text)
                    {
                        case "Стрижка" :
                        notFullInfo[chatId].Service("Стрижка", 30m, "45 мин");
                        _stages[chatId] = Stages.ChouseMaster;
                        return "Выберите мастера: \n Максим \n Алексей ";

                        case "Борода" :
                        notFullInfo[chatId].Service("Борода", 20m, "20 мин");
                        _stages[chatId] = Stages.ChouseMaster;
                        return "Выберите мастера: \n Максим \n Алексей ";

                        case "Стрижка + Борода" :
                        notFullInfo[chatId].Service("Стрижка + Борода", 45m, "1 час");
                        _stages[chatId] = Stages.ChouseMaster;
                        return "Выберите мастера:\n Максим \n Алексей ";

                        default :
                        return "Выберите из предоставленных услуг";
                    }

                case Stages.ChouseMaster :
                switch (text)
                {
                    case "Алексей" :
                    notFullInfo[chatId].ChouseMaster = text;
                    _stages[chatId] = Stages.Date;
                    PrintDays();
                    return "Выберите дату";

                    case "Максим" :
                    notFullInfo[chatId].ChouseMaster = text;
                    _stages[chatId] = Stages.Date;
                    PrintDays();
                    return "Выберите дату";

                    case "Любой свободный" :
                    notFullInfo[chatId].ChouseMaster = text;
                    PrintDays();
                    _stages[chatId] = Stages.Date;

                    return "Выберите дату";

                    default :
                    return "Выберите пожалуйста мастера";
                }

                case Stages.Date :                

                if (IsValidDay(text, out DateOnly date))
                {
                    notFullInfo[chatId].DateService = date;
                    _stages[chatId] = Stages.Time;
                 return "Выберите время записи: ";
                }
                else
                {
                    notFullInfo.Remove(chatId);
                    _stages[chatId] = Stages.Date;
                    return "Введите рабочий день!";
                }

                case Stages.Time :
                HaircutRequest requse = notFullInfo[chatId];

                if (!TimeOnly.TryParseExact(text, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly time)
                || !GetSlots(requse).Contains(time))
                {
                    return "Выберите время из списка";
                }

                requse.Time = time;

                if (requse.ChouseMaster == "Любой свободный")
                {
                    requse.ChouseMaster = GetAnyMaster(_schedule, requse.DateService, time, _masters, requse.Duraction, _bookings)!;
                }

                _stages[chatId] = Stages.Name;
                return "Введите ваше имя";

                case Stages.Name : 
                notFullInfo[chatId].Name = text;
                _stages[chatId] = Stages.PhoneNumber;

                return "Введите ваш номер телефона:";

                case Stages.PhoneNumber :
                string digits = OnlyDigits(text);
                if(digits.Length < 9 || digits.Length > 12)
                {
                    _stages[chatId] = Stages.PhoneNumber;
                   return "Попробуйте еще раз";
                    
                }
                else
                {
                    notFullInfo[chatId].Descriptions = digits;
                    _stages[chatId] = Stages.Description;
                    return "Введите желаемую стрижку или пожелания к ней: ";
                }

                case Stages.Description : 
                notFullInfo[chatId].Descriptions = text;
                _stages[chatId] = Stages.Confirmation;
                var r = notFullInfo[chatId];
                return $"Проверим вашу заявку:\nВаше имя: {r.Name}\nВаш номеп телефона: {r.PhoneNumber}\nДата записи {r.DateService}\nВремя записи {r.Time}\nОписание проблемы {r.Descriptions}\n Врено: (Да/Нет)";

                case Stages.Confirmation :

                switch(text)
                {
                    case "Да" :
                    var repair = notFullInfo[chatId];
                    repair.CreatedAt = DateTime.Now;
                    repair.Id = count++;
                    _stages[chatId] = Stages.Menu;
                    SaveRequest(notFullInfo[chatId]);
                    RequestComleted?.Invoke(repair);
                    notFullInfo.Remove(chatId);
                    _stages[chatId] = Stages.Menu;
                    return "Запись прошла успешно!";

                    case "Нет" :
                    notFullInfo[chatId] = new HaircutRequest {ChatId = chatId};
                    _stages[chatId] = Stages.Service;
                    return "Давайте заполним заявку еще раз.\nВведите желаемую услугу";

                    default :
                    return "Выберите ( Да / Нет )";
                }

                 default : 
                 return "Что-то пошло не так, напишите /start";
                
            }
        }
    
    
    public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
    {
        return !(endA <= startB || endB <= startA); // пересекается ли запись 
    }

    public static List<TimeOnly> GetFreeSlot (WorkSchedule schedule, DateOnly date, string master, TimeSpan duraction, List<Booking> bookings)
    {
        List<TimeOnly> result = new List<TimeOnly>(); // создание (пока еще пустого) списка с записями 
        var slot = schedule.Open; // создаем переменную типа TimeOnly - это наш слот запсии, в которе передаем начальное значение - открытие магазина 

        while(slot < schedule.Close) // создаем цикл, заполняюший список до конца. schedule.Close - время закрытия барбера, поэтому он не <=
        {
            DateTime start = date.ToDateTime(slot); // создаем переменную начала записи
            DateTime end = start + duraction; // создаем переменную окончания записи

            bool isFree = true; // булевая переменная проверки свободно ли время мастера 

            if (end > date.ToDateTime(schedule.Close)) // если вермя конца записи равно или больше закрытия, то меняем значение на ложное 
            {
                isFree = false;
            }

            foreach (var b in bookings)
            {
                if(b.Master == master && Overlaps(start, end, b.Start, b.End)) // проверка записи у мастера. Мастер и свободно ли у него время
                //если да, то меняем на ложное
                {
                    isFree = false;
                }
            }

            if(isFree)
            {
                result.Add(slot); // если у мастера время было свободно, то добавляем слот записи в список
            }

            slot = slot.Add(schedule.Step); // изменяем значение слота на +шаг и идем по списку дальше
        }
        
        return result;
    }

    public List<TimeOnly> GetFreeSlotsAny (WorkSchedule schedule, DateOnly date, List<string> masters, TimeSpan duraction, List<Booking> bookings)
    {
        List<TimeOnly> getFreeSlotsAny = new();

        foreach(var m in masters)
        {
            var slot = GetFreeSlot(schedule, date, m, duraction, bookings);
            
            getFreeSlotsAny = slot.Union(getFreeSlotsAny).OrderBy(t => t).ToList();

        }
        return getFreeSlotsAny;
    }

    public string? GetAnyMaster (WorkSchedule schedule, DateOnly date, TimeOnly time, List<string> masters, TimeSpan duraction, List<Booking> bookings)
    {
        foreach(var m in masters)
        {
            var slot = GetFreeSlot(schedule, date, m, duraction, bookings);
            if (slot.Contains(time))
            {
                return m;
            }
        }

        return null;
    }

    public static bool IsValidDay(string text, out DateOnly date)
    {

     bool isValid = DateOnly.TryParseExact(text, "dd.MM",CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parseDate);

     var dayOfWeek = parseDate.DayOfWeek;
     if(!isValid || dayOfWeek == DayOfWeek.Sunday)
    {
        
        date = default;
        return false;
    }
        date = parseDate;
        return true;         
    }
    
    public static void PrintDays()
    {
        List<DateOnly> availableDays = new();

        DateOnly dateNow= DateOnly.FromDateTime(DateTime.Now); // сегодня 

        DateOnly twoWeeksDate = dateNow.AddDays(14); 
        
        System.Console.WriteLine("Выберите день недели для записи");

        while (dateNow <= twoWeeksDate)
        {
            availableDays.Add(dateNow);
            dateNow = dateNow.AddDays(1);
        }

        foreach (var a in availableDays)
        {
            if (a.DayOfWeek == DayOfWeek.Sunday)
            {
                System.Console.WriteLine($"{a.DayOfWeek} - Выходной");
            }
            else
            {
                System.Console.WriteLine($"{a.DayOfWeek} - {a.ToString("dd.MM")}");
            }
        }
    }

    List<TimeOnly> GetSlots(HaircutRequest r)
{
    if (r.ChouseMaster == "Любой свободный")
        return GetFreeSlotsAny(_schedule, r.DateService, _masters, r.Duraction, _bookings);

    return GetFreeSlot(_schedule, r.DateService, r.ChouseMaster, r.Duraction, _bookings);
}

public string OnlyDigits (string text)
    {
        string pattern = @"\D";
        string target = "";
        Regex regex = new(pattern);
        string isValidPhoneNumber = text.Replace(pattern, target);
        text = isValidPhoneNumber;
        
        return text;
    }

    public void SaveRequest (HaircutRequest request)
    {
        File.AppendAllText("repair.txt", request + Environment.NewLine);
    }

    public event Action<HaircutRequest>? RequestComleted;

}
