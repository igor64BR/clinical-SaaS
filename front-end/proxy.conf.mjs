const target = process.env.API_PROXY_TARGET ?? 'http://localhost:5080';

export default {
  '/api': { target, secure: false },
  '/hubs': { target, secure: false, ws: true },
  '/health': { target, secure: false },
};
