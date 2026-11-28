using Viamatica.Domain.Common;

namespace Viamatica.Domain.Identity;

/// <summary>Opción del menú del portal (tabla <c>menu</c>), asignada a roles en <c>rolmenu</c>.</summary>
public sealed class MenuItem : Entity<int>
{
    private readonly List<RoleMenu> _roles = [];

    private MenuItem()
    {
    }

    public MenuItem(int id, string title, string icon, string route, int displayOrder)
    {
        Id = id;
        Title = title;
        Icon = icon;
        Route = route;
        DisplayOrder = displayOrder;
        IsActive = true;
    }

    public string Title { get; private set; } = null!;
    public string Icon { get; private set; } = null!;
    public string Route { get; private set; } = null!;
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<RoleMenu> Roles => _roles;
}

/// <summary>Asignación de una opción de menú a un rol.</summary>
public sealed class RoleMenu
{
    private RoleMenu()
    {
    }

    public RoleMenu(int roleId, int menuItemId)
    {
        RoleId = roleId;
        MenuItemId = menuItemId;
    }

    public int RoleId { get; private set; }
    public int MenuItemId { get; private set; }
}
