/** @type {import('next').NextConfig} */
const nextConfig = {
  reactStrictMode: true,
  transpilePackages: ['@pcf/ui', '@pcf/types', '@pcf/utils'],
}

module.exports = nextConfig
