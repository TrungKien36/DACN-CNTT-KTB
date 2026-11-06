import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  reactStrictMode: true,
  distDir: process.env.NEXT_BUILD_DIR || ".next",
  // Ensure transpile and image configs if needed
  images: {
    unoptimized: true,
  },
};

export default nextConfig;
