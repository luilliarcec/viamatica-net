// Proxy del servidor de desarrollo: reenvía /api al backend.
// Cambia el destino con la variable API_URL (por defecto http://localhost:8080).
const target = process.env.API_URL ?? 'http://localhost:8080';

export default {
  '/api': {
    target,
    secure: false,
    changeOrigin: true,
    logLevel: 'warn',
  },
};
