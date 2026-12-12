using System.ComponentModel.DataAnnotations;

namespace Web_quan_ly_su_kien.Models
{
    public class EventType
    {
        [Key]
        [StringLength(20)]
        [Required(ErrorMessage = "Vui lòng nhập mã loại sự kiện.")]
        [RegularExpression(@"^TEV[A-Za-z0-9_-]+$", ErrorMessage = "Mã loại sự kiện phải bắt đầu bằng TEV (ví dụ: TEV001).")]
        [Display(Name = "Mã loại sự kiện")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập tên loại sự kiện.")]
        [Display(Name = "Tên loại sự kiện")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Danh sách sự kiện")]
        public ICollection<Event>? Events { get; set; }
    }
}
