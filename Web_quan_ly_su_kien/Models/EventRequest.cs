using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Web_quan_ly_su_kien.Models
{
    public class EventRequest
    {
        public int Id { get; set; }

        // "Create", "Edit", "Delete"
        [Required]
        [StringLength(20)]
        [Display(Name = "Loại yêu cầu")]
        public string RequestType { get; set; } = string.Empty;

        // "Pending", "Approved", "Rejected"
        [Required]
        [StringLength(20)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; } = "Pending";

        [Required]
        [StringLength(20)]
        [Display(Name = "Mã sự kiện")]
        public string EventCode { get; set; } = string.Empty;

        [Display(Name = "Tên sự kiện")]
        public string? ProposedName { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Ngày tổ chức")]
        public DateTime ProposedEventDate { get; set; }

        [Display(Name = "Địa điểm")]
        public string? ProposedLocation { get; set; }

        [StringLength(2000)]
        [Display(Name = "Mô tả sự kiện")]
        public string? ProposedDescription { get; set; }

        [StringLength(300)]
        [Display(Name = "Hình ảnh")]
        public string? ProposedImagePath { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Loại sự kiện")]
        public string ProposedEventTypeCode { get; set; } = string.Empty;

        [ForeignKey(nameof(ProposedEventTypeCode))]
        [Display(Name = "Loại sự kiện")]
        public EventType? EventType { get; set; }

        [Required]
        public string RequestedByUserId { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Người gửi yêu cầu")]
        public string RequestedByEmail { get; set; } = string.Empty;

        [Display(Name = "Thời gian gửi")]
        public DateTime RequestedAt { get; set; } = DateTime.Now;

        [Display(Name = "Admin xét duyệt")]
        public string? ReviewedByEmail { get; set; }

        [Display(Name = "Thời gian xét duyệt")]
        public DateTime? ReviewedAt { get; set; }

        [StringLength(300)]
        [Display(Name = "Ghi chú của Admin")]
        public string? AdminNote { get; set; }
    }
}
