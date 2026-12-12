namespace Investment_Platform_Project.Model
{
    // מייצג הודעת צ'אט בודדת בין לקוח למנהל השקעות
    public class ChatMessage:BaseEntity
    {
        public int ClientId { get; set; } // מזהה הלקוח שאליו משויכת השיחה
        public int ManagerId { get; set; } // מזהה המנהל שאליו משויכת השיחה
        public string Sender { get; set; } // שם השולח לתצוגה
        public string Text { get; set; } // תוכן ההודעה
        public string Time { get; set; } // שעת שליחת ההודעה בפורמט HH:mm
    }
}