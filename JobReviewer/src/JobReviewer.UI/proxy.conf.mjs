// API_URL is set by the browser tests, which run the API on a free port.
export default {
  '/api': {
    target: process.env.API_URL ?? 'http://localhost:5224',
  },
};
