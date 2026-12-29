// Reads the iteration state and compares approved tests with it. Used by the hook and by iteration.mjs.
import { createHash } from 'node:crypto';
import { existsSync, readFileSync, realpathSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';

export const iterationFolder = startFolder => join(startFolder, '.claude', 'iteration');
export const stateFile = startFolder => join(iterationFolder(startFolder), 'state.json');
export const approvedCopiesFolder = startFolder => join(iterationFolder(startFolder), 'approved-tests');

/** Returns null when no iteration is active. Throws when the file is not valid JSON. */
export function readState(startFolder) {
  const path = stateFile(startFolder);
  return existsSync(path) ? JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, '')) : null;
}

/** One spelling per file: links resolved, and lower case where the file system usually ignores case. */
export function canonicalPath(path) {
  let existingPart = resolve(path);
  const missingParts = [];

  while (!existsSync(existingPart) && dirname(existingPart) !== existingPart) {
    missingParts.unshift(basename(existingPart));
    existingPart = dirname(existingPart);
  }

  const fullPath = join(realpathSync.native(existingPart), ...missingParts);
  return process.platform === 'linux' ? fullPath : fullPath.toLowerCase();
}

export const checksum = path => createHash('sha256').update(readFileSync(path)).digest('hex');

export const hasException = (state, file) => (state.exceptions ?? []).some(exception => exception.file === file);

/** Protected files without an exception that were changed or deleted. */
export function findChangedTests(state) {
  return Object.entries(state.protectedTests ?? {})
    .filter(([file]) => !hasException(state, file))
    .filter(([file, approvedChecksum]) => {
      const path = join(state.repository, file);
      return !existsSync(path) || checksum(path) !== approvedChecksum;
    })
    .map(([file]) => file);
}
