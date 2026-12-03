"use client";

import { useEffect } from "react";

const LEGACY_CACHE_PREFIXES = ["workbox", "precache", "react", "cra", "sw"];
const LEGACY_SW_SCRIPT_SUFFIXES = ["/service-worker.js", "/sw.js"];

function shouldDeleteCache(cacheName: string): boolean {
  const normalized = cacheName.toLowerCase();
  return LEGACY_CACHE_PREFIXES.some((prefix) => normalized.includes(prefix));
}

function isLegacyRegistration(registration: ServiceWorkerRegistration): boolean {
  const activeScriptUrl = registration.active?.scriptURL;
  const waitingScriptUrl = registration.waiting?.scriptURL;
  const installingScriptUrl = registration.installing?.scriptURL;

  return [activeScriptUrl, waitingScriptUrl, installingScriptUrl]
    .filter((scriptUrl): scriptUrl is string => Boolean(scriptUrl))
    .some((scriptUrl) => LEGACY_SW_SCRIPT_SUFFIXES.some((suffix) => scriptUrl.endsWith(suffix)));
}

export default function LegacyServiceWorkerCleanup() {
  useEffect(() => {
    if (typeof window === "undefined") {
      return;
    }

    if (!("serviceWorker" in navigator)) {
      return;
    }

    void navigator.serviceWorker.getRegistrations().then((registrations) => {
      registrations.forEach((registration) => {
        if (isLegacyRegistration(registration)) {
          void registration.unregister();
        }
      });
    });

    if ("caches" in window) {
      void caches.keys().then((cacheNames) => {
        cacheNames
          .filter(shouldDeleteCache)
          .forEach((cacheName) => {
            void caches.delete(cacheName);
          });
      });
    }
  }, []);

  return null;
}
