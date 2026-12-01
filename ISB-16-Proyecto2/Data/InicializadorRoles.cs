using Microsoft.AspNetCore.Identity;

namespace ISB_16_Proyecto2.Data
{
    public static class InicializadorRoles
    {
        public static async Task SembrarRolesAsync(IServiceProvider servicios)
        {
            var gestorRoles = servicios.GetRequiredService<RoleManager<IdentityRole>>();
            string[] roles = { "Cliente", "Conductor" };

            foreach (var rol in roles)
            {
                if (!await gestorRoles.RoleExistsAsync(rol))
                {
                    await gestorRoles.CreateAsync(new IdentityRole(rol));
                }
            }
        }
    }
}