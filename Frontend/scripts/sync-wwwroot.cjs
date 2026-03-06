#!/usr/bin/env node

/**
 * Copies the freshly generated React build artefacts into the
 * ASP.NET backend's `wwwroot` folder so static content is kept in sync.
 */

const fs = require('fs/promises');
const path = require('path');

const projectRoot = path.resolve(__dirname, '..');
const buildDir = path.join(projectRoot, 'build');
const wwwRootDir = path.resolve(projectRoot, '..', 'Backend', 'wwwroot');

async function directoryExists(dir) {
  try {
    const stats = await fs.stat(dir);
    return stats.isDirectory();
  } catch {
    return false;
  }
}

async function main() {
  if (!(await directoryExists(buildDir))) {
    console.error(`Build output not found at: ${buildDir}`);
    console.error('Make sure `npm run build` completes successfully first.');
    process.exit(1);
  }

  console.log(`Syncing frontend build -> ${wwwRootDir}`);

  // Clean the destination folder to avoid stale assets.
  await fs.rm(wwwRootDir, { recursive: true, force: true });
  await fs.mkdir(wwwRootDir, { recursive: true });

  // Copy the entire build output.
  await fs.cp(buildDir, wwwRootDir, { recursive: true });

  console.log('Sync complete.');
}

main().catch((err) => {
  console.error('Failed to sync build output:', err);
  process.exit(1);
});

