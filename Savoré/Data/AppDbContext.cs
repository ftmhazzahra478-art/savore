using Savoré.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;


namespace Savoré.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Users> Users { get; set; }
        public DbSet<Menu> Menus { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<MenuIngredient> MenuIngredients { get; set; }
        public DbSet<Savoré.Models.Table> Tables { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OrderItemIngredient> OrderItemIngredients { get; set; }
        public DbSet<Review> Reviews { get; set; }




        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // MenuIngredient
            modelBuilder.Entity<MenuIngredient>(entity =>
            {
                entity.HasOne(mi => mi.Menu)
                      .WithMany(m => m.MenuIngredients)
                      .HasForeignKey(mi => mi.MenuId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(mi => mi.Ingredient)
                      .WithMany(i => i.MenuIngredients)
                      .HasForeignKey(mi => mi.IngredientId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // OrderItem
            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.HasOne(oi => oi.Order)
                      .WithMany(o => o.OrderItems)
                      .HasForeignKey(oi => oi.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(oi => oi.Menu)
                      .WithMany()
                      .HasForeignKey(oi => oi.MenuId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // OrderItemIngredient
            modelBuilder.Entity<OrderItemIngredient>(entity =>
            {
                entity.HasOne(oii => oii.OrderItem)
                      .WithMany(oi => oi.OrderItemIngredients)
                      .HasForeignKey(oii => oii.OrderItemId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(oii => oii.Ingredient)
                      .WithMany()
                      .HasForeignKey(oii => oii.IngredientId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // Seed data meja 1-20
            modelBuilder.Entity<Savoré.Models.Table>().HasData(
                Enumerable.Range(1, 20).Select(i => new Savoré.Models.Table
                {
                    Id = i,
                    Number = i,
                    IsOccupied = false
                }).ToArray()
            );
        }
    }
}