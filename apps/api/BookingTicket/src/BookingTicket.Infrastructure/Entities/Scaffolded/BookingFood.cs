using System;
using System.Collections.Generic;

namespace BookingTicket.Infrastructure.Entities.Scaffolded;

public partial class BookingFood
{
    public int BookingFoodId { get; set; }

    public int BookingId { get; set; }

    public int FoodItemId { get; set; }

    public string FoodName { get; set; } = null!;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public virtual Booking Booking { get; set; } = null!;

    public virtual FoodItem FoodItem { get; set; } = null!;
}
