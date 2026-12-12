using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Web_quan_ly_su_kien.Models
{
    public class FollowedEvent
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public IdentityUser? User { get; set; }

        [Required]
        [StringLength(20)]
        public string EventCode { get; set; } = string.Empty;

        [ForeignKey(nameof(EventCode))]
        public Event? Event { get; set; }

        [Display(Name = "Ngày theo dõi")]
        public DateTime FollowedAt { get; set; } = DateTime.Now;
    }
}
