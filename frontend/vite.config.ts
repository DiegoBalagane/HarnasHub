import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'
import { VitePWA } from 'vite-plugin-pwa'

const apiTarget = process.env.API_PROXY_TARGET ?? 'https://localhost:7165'

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    react(),
    tailwindcss(),
    VitePWA({
      // 'prompt' (not 'autoUpdate'): a new worker waits, and no tab is ever reloaded on its own. PwaUpdatePrompt
      // asks people on an old build to refresh and switches the worker over.
      registerType: 'prompt',
      // Registration is handled by the PwaUpdatePrompt component via virtual:pwa-register/react instead.
      injectRegister: false,
      includeAssets: ['favicon.svg', 'apple-touch-icon.png'],
      workbox: {
        // The app shell (index.html) is NOT precached: opening the app always asks the server for the current
        // index.html first (NetworkFirst below), which references the newest hashed bundles — so anyone who opens
        // or logs into the app gets the latest deployed version straight away. The
        // cached copy is only a fallback when the network is down or slow. Already-open tabs, and pages served from
        // that copy, are asked to refresh by PwaUpdatePrompt.
        // The video compressor is large and only needed to add a film, so it is fetched when that happens.
        globIgnores: ['**/index.html', '**/video-compressor-*.js'],
        navigateFallback: null,
        cleanupOutdatedCaches: true,
        runtimeCaching: [
          {
            // API/hub navigations (e.g. /api/auth/discord/login during OAuth) must always hit the network.
            urlPattern: ({ request, url }) =>
              request.mode === 'navigate' &&
              !url.pathname.startsWith('/api/') &&
              !url.pathname.startsWith('/hubs/'),
            handler: 'NetworkFirst',
            options: {
              cacheName: 'app-shell',
              networkTimeoutSeconds: 4,
              expiration: { maxEntries: 5 },
            },
          },
        ],
      },
      manifest: {
        name: 'HarnasHub',
        short_name: 'HarnasHub',
        description: 'Team management platform for HArnasiESport',
        theme_color: '#11151b',
        background_color: '#11151b',
        display: 'standalone',
        start_url: '/',
        icons: [
          { src: 'pwa-192x192.png', sizes: '192x192', type: 'image/png' },
          { src: 'pwa-512x512.png', sizes: '512x512', type: 'image/png' },
          { src: 'pwa-512x512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
        ],
      },
    }),
  ],
  server: {
    port: 5173,
    // Same origin as in production, so the session cookie works in development too.
    proxy: {
      '/api': { target: apiTarget, secure: false },
      '/hubs': { target: apiTarget, secure: false, ws: true },
    },
  },
})
