public class HaircutRequest
{
    public decimal Price{get; set;}
    public string SelectName{get; set;}
    public TimeSpan Duraction {get; set;}
    public DateOnly DateService {get; set;}
    public TimeOnly Time{get; set;} 
    public string ChouseMaster{get; set;} = "";
    public string PhoneNumber{get; set;} = "";
    public string Name{get; set;} = "";
    public long ChatId{get; set;}
    public int Id{get; set;}
    public string Descriptions {get; set;}
    public DateTime CreatedAt {get; set;}
    public string Service(string name, decimal price, string duraction)
    {
        SelectName = name;
        Price = price;

        return $"Услуга {name}, цена {price}, длительность {duraction}";
    }
}