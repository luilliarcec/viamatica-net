/** Opción de menú tal como la guarda la base de datos (tabla `menu`) y la devuelve `GET /api/menu`. */
export interface MenuItem {
  id: number;
  title: string;
  icon: string;
  route: string;
  order: number;
}
