using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Web_quan_ly_su_kien.Models
{
    public class Event
    {
        [Key]
        [StringLength(20)]
        [Required(ErrorMessage = "Vui lòng nhập mã sự kiện.")]
        [RegularExpression(@"^EV[A-Za-z0-9_-]+$", ErrorMessage = "Mã sự kiện phải bắt đầu bằng EV (ví dụ: EV001).")]
        [Display(Name = "Mã sự kiện")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập tên sự kiện.")]
        [Display(Name = "Tên sự kiện")]
        public string? Name { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Ngày tổ chức")]
        public DateTime EventDate { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa điểm tổ chức.")]
        [Display(Name = "Địa điểm")]
        public string? Location { get; set; }

        [StringLength(2000, ErrorMessage = "Mô tả không được vượt quá 2000 ký tự.")]
        [Display(Name = "Mô tả sự kiện")]
        public string? Description { get; set; }

        [StringLength(300)]
        [Display(Name = "Hình ảnh")]
        public string? ImagePath { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn loại sự kiện.")]
        [StringLength(20)]
        [Display(Name = "Loại sự kiện")]
        public string EventTypeCode { get; set; } = string.Empty;

        [ForeignKey(nameof(EventTypeCode))]
        [Display(Name = "Loại sự kiện")]
        public EventType? EventType { get; set; }

        public string? CreatedByUserId { get; set; }

        [Display(Name = "Người tạo")]
        public string? CreatedByEmail { get; set; }

        [Display(Name = "Ngày tạo")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsCreatedByUser { get; set; }

        public ICollection<FollowedEvent>? FollowedEvents { get; set; }
    }
}
