#!/usr/bin/env node

/**
 * Removes the build folder (Frontend) and wwwroot folder (Backend)
 * before starting a fresh build.
 */

const fs = require('fs/promises');
const path = require('path');

const projectRoot = path.resolve(__dirname, '..');
const buildDir = path.join(projectRoot, 'build');
const wwwRootDir = path.resolve(projectRoot, '..', 'Backend', 'wwwroot');

async function main() {
  console.log('Cleaning build directories...');

  // Remove build folder if it exists
  try {
    await fs.rm(buildDir, { recursive: true, force: true });
    console.log(`✓ Removed: ${buildDir}`);
  } catch (err) {
    console.warn(`Warning: Could not remove ${buildDir}:`, err.message);
  }

  // Remove wwwroot folder if it exists
  try {
    await fs.rm(wwwRootDir, { recursive: true, force: true });
    console.log(`✓ Removed: ${wwwRootDir}`);
  } catch (err) {
    console.warn(`Warning: Could not remove ${wwwRootDir}:`, err.message);
  }

  console.log('Cleanup complete. Ready to build.\n');
}

main().catch((err) => {
  console.error('Failed to clean build directories:', err);
  process.exit(1);
});

