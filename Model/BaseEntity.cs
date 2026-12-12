// Model\BaseEntity.cs
namespace Investment_Platform_Project.Model
{
    public class BaseEntity
    {
        public int Id { get; set; }

        public BaseEntity() { }

        public BaseEntity(int id)
        {
            Id = id;
        }
    }
}