using System;
using System.Collections.Generic;

namespace AutoLineSharedLibrary.Responses
{
    public class AdminStatsDto
    {
        public int TotalUsers { get; set; }
        public int NewUsersThisWeek { get; set; }
        public int TotalProducts { get; set; }
        public int NewProductsThisWeek { get; set; }
        public int TotalCategories { get; set; }
        public int TotalOrders { get; set; }
        public int NewOrdersThisWeek { get; set; }
        public List<OrderDto> PendingOrders { get; set; } = new();
        public DateTime GeneratedAt { get; set; }
    }
}
