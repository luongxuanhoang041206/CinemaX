using System;
using System.Collections.Generic;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;

namespace BookingTicket.Infrastructure.Persistence.Scaffolded;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<BankTransaction> BankTransactions { get; set; }

    public virtual DbSet<Booking> Bookings { get; set; }

    public virtual DbSet<BookingCombo> BookingCombos { get; set; }

    public virtual DbSet<BookingDetail> BookingDetails { get; set; }

    public virtual DbSet<BookingFood> BookingFoods { get; set; }

    public virtual DbSet<Cinema> Cinemas { get; set; }

    public virtual DbSet<Combo> Combos { get; set; }

    public virtual DbSet<ComboDetail> ComboDetails { get; set; }

    public virtual DbSet<FoodItem> FoodItems { get; set; }

    public virtual DbSet<Genre> Genres { get; set; }

    public virtual DbSet<Movie> Movies { get; set; }

    public virtual DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<Promotion> Promotions { get; set; }

    public virtual DbSet<PromotionRedemption> PromotionRedemptions { get; set; }

    public virtual DbSet<Review> Reviews { get; set; }

    public virtual DbSet<RevokedAccessToken> RevokedAccessTokens { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<Seat> Seats { get; set; }

    public virtual DbSet<Showtime> Showtimes { get; set; }

    public virtual DbSet<ShowtimeSeat> ShowtimeSeats { get; set; }

    public virtual DbSet<SystemSetting> SystemSettings { get; set; }

    public virtual DbSet<Ticket> Tickets { get; set; }

    public virtual DbSet<TicketCheckInLog> TicketCheckInLogs { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<WebsiteContent> WebsiteContents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasIndex(e => e.CreatedAt, "IX_AuditLogs_CreatedAt");

            entity.HasIndex(e => new { e.EntityType, e.EntityId, e.CreatedAt }, "IX_AuditLogs_Entity").HasFilter("([EntityType] IS NOT NULL)");

            entity.Property(e => e.Action).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_AuditLogs_CreatedAt");
            entity.Property(e => e.EntityId).HasMaxLength(50);
            entity.Property(e => e.EntityType).HasMaxLength(50);
            entity.Property(e => e.IpAddress)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .HasDefaultValue("Success", "DF_AuditLogs_Status");

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_AuditLogs_Users");
        });

        modelBuilder.Entity<BankTransaction>(entity =>
        {
            entity.HasIndex(e => e.PaymentId, "IX_BankTransactions_PaymentId").HasFilter("([PaymentId] IS NOT NULL)");

            entity.HasIndex(e => e.ProviderTransactionId, "UQ_BankTransactions_ProviderTransactionId").IsUnique();

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Content).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_BankTransactions_CreatedAt");
            entity.Property(e => e.ReferenceCode).HasMaxLength(100);
            entity.Property(e => e.Result)
                .HasMaxLength(50)
                .IsUnicode(false);

            entity.HasOne(d => d.Payment).WithMany(p => p.BankTransactions)
                .HasForeignKey(d => d.PaymentId)
                .HasConstraintName("FK_BankTransactions_Payments");
        });

        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasIndex(e => e.ExpiresAt, "IX_Bookings_Pending_ExpiresAt").HasFilter("([Status]='Pending')");

            entity.HasIndex(e => e.ShowtimeId, "IX_Bookings_ShowtimeId");

            entity.HasIndex(e => new { e.UserId, e.CreatedAt }, "IX_Bookings_User_CreatedAt").IsDescending(false, true);

            entity.HasIndex(e => new { e.BookingId, e.ShowtimeId }, "UQ_Bookings_Booking_Showtime").IsUnique();

            entity.HasIndex(e => e.BookingCode, "UX_Bookings_BookingCode")
                .IsUnique()
                .HasFilter("([BookingCode] IS NOT NULL)");

            entity.Property(e => e.BookingCode)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Bookings_CreatedAt");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Pending", "DF_Bookings_Status");
            entity.Property(e => e.SubtotalAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.TotalAmount)
                .HasComputedColumnSql("([SubtotalAmount]-[DiscountAmount])", true)
                .HasColumnType("decimal(19, 2)");

            entity.HasOne(d => d.Showtime).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.ShowtimeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Bookings_Showtimes");

            entity.HasOne(d => d.User).WithMany(p => p.Bookings)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Bookings_Users");
        });

        modelBuilder.Entity<BookingCombo>(entity =>
        {
            entity.HasIndex(e => e.ComboId, "IX_BookingCombos_ComboId");

            entity.HasIndex(e => new { e.BookingId, e.ComboId }, "UQ_BookingCombos_Booking_Combo").IsUnique();

            entity.Property(e => e.ComboName).HasMaxLength(150);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Booking).WithMany(p => p.BookingCombos)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingCombos_Bookings");

            entity.HasOne(d => d.Combo).WithMany(p => p.BookingCombos)
                .HasForeignKey(d => d.ComboId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingCombos_Combos");
        });

        modelBuilder.Entity<BookingDetail>(entity =>
        {
            entity.HasIndex(e => e.ShowtimeSeatId, "IX_BookingDetails_ShowtimeSeatId");

            entity.HasIndex(e => new { e.BookingId, e.ShowtimeSeatId }, "UQ_BookingDetails_Booking_Seat").IsUnique();

            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Booking).WithMany(p => p.BookingDetails)
                .HasPrincipalKey(p => new { p.BookingId, p.ShowtimeId })
                .HasForeignKey(d => new { d.BookingId, d.ShowtimeId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingDetails_Bookings");

            entity.HasOne(d => d.ShowtimeSeat).WithMany(p => p.BookingDetails)
                .HasPrincipalKey(p => new { p.ShowtimeSeatId, p.ShowtimeId })
                .HasForeignKey(d => new { d.ShowtimeSeatId, d.ShowtimeId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingDetails_ShowtimeSeats");
        });

        modelBuilder.Entity<BookingFood>(entity =>
        {
            entity.HasIndex(e => e.FoodItemId, "IX_BookingFoods_FoodItemId");

            entity.HasIndex(e => new { e.BookingId, e.FoodItemId }, "UQ_BookingFoods_Booking_Food").IsUnique();

            entity.Property(e => e.FoodName).HasMaxLength(150);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Booking).WithMany(p => p.BookingFoods)
                .HasForeignKey(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingFoods_Bookings");

            entity.HasOne(d => d.FoodItem).WithMany(p => p.BookingFoods)
                .HasForeignKey(d => d.FoodItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BookingFoods_FoodItems");
        });

        modelBuilder.Entity<Cinema>(entity =>
        {
            entity.HasIndex(e => e.City, "IX_Cinemas_City").HasFilter("([IsActive]=(1))");

            entity.Property(e => e.Address).HasMaxLength(255);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Cinemas_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Cinemas_IsActive");
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.Phone)
                .HasMaxLength(15)
                .IsUnicode(false);
        });

        modelBuilder.Entity<Combo>(entity =>
        {
            entity.HasIndex(e => e.Name, "UQ_Combos_Name").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Combos_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Combos_IsActive");
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");
        });

        modelBuilder.Entity<ComboDetail>(entity =>
        {
            entity.HasKey(e => new { e.ComboId, e.FoodItemId });

            entity.HasIndex(e => e.FoodItemId, "IX_ComboDetails_FoodItemId");

            entity.HasOne(d => d.Combo).WithMany(p => p.ComboDetails)
                .HasForeignKey(d => d.ComboId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComboDetails_Combos");

            entity.HasOne(d => d.FoodItem).WithMany(p => p.ComboDetails)
                .HasForeignKey(d => d.FoodItemId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ComboDetails_FoodItems");
        });

        modelBuilder.Entity<FoodItem>(entity =>
        {
            entity.HasIndex(e => e.Name, "UQ_FoodItems_Name").IsUnique();

            entity.Property(e => e.Category).HasMaxLength(50);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_FoodItems_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_FoodItems_IsActive");
            entity.Property(e => e.Name).HasMaxLength(150);
            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");
        });

        modelBuilder.Entity<Genre>(entity =>
        {
            entity.HasIndex(e => e.GenreName, "UQ_Genres_GenreName").IsUnique();

            entity.Property(e => e.GenreName).HasMaxLength(50);
        });

        modelBuilder.Entity<Movie>(entity =>
        {
            entity.HasIndex(e => new { e.Status, e.ReleaseDate }, "IX_Movies_Status_ReleaseDate");

            entity.Property(e => e.Actors).HasMaxLength(500);
            entity.Property(e => e.AgeRating)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Movies_CreatedAt");
            entity.Property(e => e.Director).HasMaxLength(100);
            entity.Property(e => e.Language).HasMaxLength(50);
            entity.Property(e => e.PosterUrl)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("ComingSoon", "DF_Movies_Status");
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.TrailerUrl)
                .HasMaxLength(500)
                .IsUnicode(false);

            entity.HasMany(d => d.Genres).WithMany(p => p.Movies)
                .UsingEntity<Dictionary<string, object>>(
                    "MovieGenre",
                    r => r.HasOne<Genre>().WithMany()
                        .HasForeignKey("GenreId")
                        .HasConstraintName("FK_MovieGenres_Genres"),
                    l => l.HasOne<Movie>().WithMany()
                        .HasForeignKey("MovieId")
                        .HasConstraintName("FK_MovieGenres_Movies"),
                    j =>
                    {
                        j.HasKey("MovieId", "GenreId");
                        j.ToTable("MovieGenres");
                        j.HasIndex(new[] { "GenreId" }, "IX_MovieGenres_GenreId");
                    });
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.HasKey(e => e.TokenId);

            entity.HasIndex(e => e.UserId, "IX_PasswordResetTokens_UserId");

            entity.HasIndex(e => e.TokenHash, "UQ_PasswordResetTokens_TokenHash").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_PasswordResetTokens_CreatedAt");
            entity.Property(e => e.TokenHash)
                .HasMaxLength(64)
                .IsUnicode(false);

            entity.HasOne(d => d.User).WithMany(p => p.PasswordResetTokens)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_PasswordResetTokens_Users");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasIndex(e => e.BookingId, "IX_Payments_BookingId");

            entity.HasIndex(e => new { e.Method, e.TransactionCode }, "UX_Payments_Method_TransactionCode")
                .IsUnique()
                .HasFilter("([TransactionCode] IS NOT NULL)");

            entity.HasIndex(e => e.BookingId, "UX_Payments_OneCollectedPerBooking")
                .IsUnique()
                .HasFilter("([Status]<>'Pending' AND [Status]<>'Failed')");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Payments_CreatedAt");
            entity.Property(e => e.Method)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Pending", "DF_Payments_Status");
            entity.Property(e => e.TransactionCode)
                .HasMaxLength(100)
                .IsUnicode(false);

            entity.HasOne(d => d.Booking).WithOne(p => p.Payment)
                .HasForeignKey<Payment>(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payments_Bookings");
        });

        modelBuilder.Entity<Promotion>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ_Promotions_Code").IsUnique();

            entity.Property(e => e.Code)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Promotions_CreatedAt");
            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.DiscountType)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.DiscountValue).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Promotions_IsActive");
            entity.Property(e => e.MaxDiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.MinOrderAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PromotionScope)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("all", "DF_Promotions_Scope");
        });

        modelBuilder.Entity<PromotionRedemption>(entity =>
        {
            entity.HasKey(e => e.RedemptionId);

            entity.HasIndex(e => new { e.PromotionId, e.UserId }, "IX_PromotionRedemptions_Promotion_User");

            entity.HasIndex(e => e.UserId, "IX_PromotionRedemptions_UserId");

            entity.HasIndex(e => e.BookingId, "UQ_PromotionRedemptions_BookingId").IsUnique();

            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.DiscountType)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.DiscountValue).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.EligibleAmount).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.PromotionScope)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.ReservedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_PromotionRedemptions_ReservedAt");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Reserved", "DF_PromotionRedemptions_Status");

            entity.HasOne(d => d.Booking).WithOne(p => p.PromotionRedemption)
                .HasForeignKey<PromotionRedemption>(d => d.BookingId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PromotionRedemptions_Bookings");

            entity.HasOne(d => d.Promotion).WithMany(p => p.PromotionRedemptions)
                .HasForeignKey(d => d.PromotionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PromotionRedemptions_Promotions");

            entity.HasOne(d => d.User).WithMany(p => p.PromotionRedemptions)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PromotionRedemptions_Users");
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasIndex(e => e.MovieId, "IX_Reviews_MovieId");

            entity.HasIndex(e => new { e.UserId, e.MovieId }, "UQ_Reviews_User_Movie").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Reviews_CreatedAt");

            entity.HasOne(d => d.Movie).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.MovieId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reviews_Movies");

            entity.HasOne(d => d.User).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reviews_Users");
        });

        modelBuilder.Entity<RevokedAccessToken>(entity =>
        {
            entity.HasKey(e => e.Jti).HasName("PK__RevokedA__C4D08C58C2AD3804");

            entity.HasIndex(e => e.ExpiresAtUtc, "IX_RevokedAccessTokens_ExpiresAtUtc");

            entity.Property(e => e.Jti).HasMaxLength(64);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasIndex(e => new { e.CinemaId, e.RoomName }, "UQ_Rooms_Cinema_Name").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Rooms_CreatedAt");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Rooms_IsActive");
            entity.Property(e => e.RoomName).HasMaxLength(50);
            entity.Property(e => e.RoomType)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("2D", "DF_Rooms_RoomType");

            entity.HasOne(d => d.Cinema).WithMany(p => p.Rooms)
                .HasForeignKey(d => d.CinemaId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rooms_Cinemas");
        });

        modelBuilder.Entity<Seat>(entity =>
        {
            entity.HasIndex(e => new { e.RoomId, e.SeatRow, e.SeatNumber }, "UQ_Seats_Room_Row_Number").IsUnique();

            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Seats_IsActive");
            entity.Property(e => e.SeatRow)
                .HasMaxLength(2)
                .IsUnicode(false);
            entity.Property(e => e.SeatType)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Normal", "DF_Seats_SeatType");

            entity.HasOne(d => d.Room).WithMany(p => p.Seats)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Seats_Rooms");
        });

        modelBuilder.Entity<Showtime>(entity =>
        {
            entity.HasIndex(e => new { e.MovieId, e.ShowDate }, "IX_Showtimes_Movie_Date");

            entity.HasIndex(e => new { e.RoomId, e.ShowDate, e.StartTime }, "UX_Showtimes_Room_Date_Start")
                .IsUnique()
                .HasFilter("([Status]<>'Cancelled')");

            entity.Property(e => e.BasePrice).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Showtimes_CreatedAt");
            entity.Property(e => e.EndTime).HasPrecision(0);
            entity.Property(e => e.StartTime).HasPrecision(0);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Active", "DF_Showtimes_Status");
            entity.Property(e => e.VipMultiplier)
                .HasDefaultValue(1.20m, "DF_Showtimes_VipMultiplier")
                .HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Movie).WithMany(p => p.Showtimes)
                .HasForeignKey(d => d.MovieId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Showtimes_Movies");

            entity.HasOne(d => d.Room).WithMany(p => p.Showtimes)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Showtimes_Rooms");
        });

        modelBuilder.Entity<ShowtimeSeat>(entity =>
        {
            entity.HasIndex(e => e.BookingId, "IX_ShowtimeSeats_BookingId").HasFilter("([BookingId] IS NOT NULL)");

            entity.HasIndex(e => new { e.HeldByUserId, e.ShowtimeId, e.Status }, "IX_ShowtimeSeats_HeldByUser");

            entity.HasIndex(e => e.HeldUntil, "IX_ShowtimeSeats_Held_HeldUntil").HasFilter("([Status]='Held')");

            entity.HasIndex(e => new { e.ShowtimeSeatId, e.ShowtimeId }, "UQ_ShowtimeSeats_Id_Showtime").IsUnique();

            entity.HasIndex(e => new { e.ShowtimeId, e.SeatId }, "UQ_ShowtimeSeats_Showtime_Seat").IsUnique();

            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Available", "DF_ShowtimeSeats_Status");

            entity.HasOne(d => d.HeldByUser).WithMany(p => p.ShowtimeSeats)
                .HasForeignKey(d => d.HeldByUserId)
                .HasConstraintName("FK_ShowtimeSeats_Users_HeldByUser");

            entity.HasOne(d => d.Seat).WithMany(p => p.ShowtimeSeats)
                .HasForeignKey(d => d.SeatId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ShowtimeSeats_Seats");

            entity.HasOne(d => d.Showtime).WithMany(p => p.ShowtimeSeats)
                .HasForeignKey(d => d.ShowtimeId)
                .HasConstraintName("FK_ShowtimeSeats_Showtimes");

            entity.HasOne(d => d.Booking).WithMany(p => p.ShowtimeSeats)
                .HasPrincipalKey(p => new { p.BookingId, p.ShowtimeId })
                .HasForeignKey(d => new { d.BookingId, d.ShowtimeId })
                .HasConstraintName("FK_ShowtimeSeats_Bookings");
        });

        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.HasKey(e => e.SettingId);

            entity.HasIndex(e => e.SettingKey, "UQ_SystemSettings_SettingKey").IsUnique();

            entity.Property(e => e.Description).HasMaxLength(255);
            entity.Property(e => e.SettingKey).HasMaxLength(100);
            entity.Property(e => e.SettingValue).HasMaxLength(1000);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_SystemSettings_UpdatedAt");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.SystemSettings)
                .HasForeignKey(d => d.UpdatedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_SystemSettings_Users");
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.HasIndex(e => e.BookingDetailId, "UQ_Tickets_BookingDetailId").IsUnique();

            entity.HasIndex(e => e.Qrtoken, "UQ_Tickets_QRToken").IsUnique();

            entity.HasIndex(e => e.TicketCode, "UQ_Tickets_TicketCode").IsUnique();

            entity.Property(e => e.IssuedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Tickets_IssuedAt");
            entity.Property(e => e.Qrtoken)
                .HasMaxLength(128)
                .IsUnicode(false)
                .HasColumnName("QRToken");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Issued", "DF_Tickets_Status");
            entity.Property(e => e.TicketCode)
                .HasMaxLength(40)
                .IsUnicode(false);

            entity.HasOne(d => d.BookingDetail).WithOne(p => p.Ticket)
                .HasForeignKey<Ticket>(d => d.BookingDetailId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tickets_BookingDetails");

            entity.HasOne(d => d.CheckedInByUser).WithMany(p => p.Tickets)
                .HasForeignKey(d => d.CheckedInByUserId)
                .HasConstraintName("FK_Tickets_CheckedInByUser");
        });

        modelBuilder.Entity<TicketCheckInLog>(entity =>
        {
            entity.HasIndex(e => e.StaffId, "IX_TicketCheckInLogs_StaffId").HasFilter("([StaffId] IS NOT NULL)");

            entity.HasIndex(e => e.TicketId, "IX_TicketCheckInLogs_TicketId");

            entity.Property(e => e.Action)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_TicketCheckInLogs_CreatedAt");
            entity.Property(e => e.Message).HasMaxLength(255);

            entity.HasOne(d => d.Staff).WithMany(p => p.TicketCheckInLogs)
                .HasForeignKey(d => d.StaffId)
                .HasConstraintName("FK_TicketCheckInLogs_Users");

            entity.HasOne(d => d.Ticket).WithMany(p => p.TicketCheckInLogs)
                .HasForeignKey(d => d.TicketId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TicketCheckInLogs_Tickets");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email, "UQ_Users_Email").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_Users_CreatedAt");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Users_IsActive");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Phone)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.Role)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Customer", "DF_Users_Role");
        });

        modelBuilder.Entity<WebsiteContent>(entity =>
        {
            entity.HasKey(e => e.ContentId);

            entity.ToTable("WebsiteContent");

            entity.HasIndex(e => e.ContentKey, "UQ_WebsiteContent_ContentKey").IsUnique();

            entity.Property(e => e.ContentKey).HasMaxLength(50);
            entity.Property(e => e.DraftJson).HasDefaultValue("{}", "DF_WebsiteContent_DraftJson");
            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysutcdatetime())", "DF_WebsiteContent_UpdatedAt");

            entity.HasOne(d => d.UpdatedByUser).WithMany(p => p.WebsiteContents)
                .HasForeignKey(d => d.UpdatedByUserId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_WebsiteContent_Users");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
