using System.Runtime.InteropServices;
using System.Globalization;
using System.Data.Common;
class Program
{
    public static void Main()
    {
        System.Console.Write("Введите пожалуйта время открытия \n");
        TimeOnly openTime = TimeOnly.ParseExact(Console.ReadLine()!, "HH:mm", CultureInfo.InvariantCulture);

        System.Console.Write("Введите пожалуйста время закрытия \n");
        TimeOnly closeTime = TimeOnly.ParseExact(Console.ReadLine()!, "HH:mm", CultureInfo.InvariantCulture);

        System.Console.WriteLine("Здравствуйте, выберите: Оставить заявку");
        var schedule = new WorkSchedule{Open = openTime, Close = closeTime};
        BotService service = new(schedule);  
 
        while(true)
        {   
            string text = Console.ReadLine();
            Console.WriteLine(service.HandleMessage(1, text));
        }
    }
}
