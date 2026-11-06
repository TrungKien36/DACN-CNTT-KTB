import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  reactStrictMode: true,
  // Ensure transpile and image configs if needed
  images: {
    unoptimized: true,
  },
};

export default nextConfig;
