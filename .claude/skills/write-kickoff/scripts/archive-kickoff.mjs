// Moves the kickoff prompt of a finished iteration to docs/iterations/<NN>-kickoff.md of the repository. Never overwrites a file.
// Usage: node archive-kickoff.mjs <repository> <kickoff file> <iteration number>
import { constants, copyFileSync, existsSync, mkdirSync, rmSync } from 'node:fs';
import { join } from 'node:path';

const [repository, kickoffFile, number] = process.argv.slice(2);

function fail(message) {
  console.error(message);
  process.exit(1);
}

if (!repository || !kickoffFile || !/^\d+$/.test(number ?? ''))
  fail('Usage: node archive-kickoff.mjs <repository> <kickoff file> <iteration number>');

const folder = join(repository, 'docs', 'iterations');
const target = join(folder, `${number.padStart(2, '0')}-kickoff.md`);

if (!existsSync(join(repository, '.git')))
  fail(`${repository} is not the root of a git repository.`);

if (!existsSync(kickoffFile))
  fail(`${kickoffFile} does not exist.`);

if (existsSync(target))
  fail(`${target} already exists.`);

mkdirSync(folder, { recursive: true });
copyFileSync(kickoffFile, target, constants.COPYFILE_EXCL);
rmSync(kickoffFile);
console.log(`Moved to ${target}`);
