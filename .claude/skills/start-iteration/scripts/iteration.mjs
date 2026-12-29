// Maintains the values of the iteration state that have to be computed: snapshots, checksums, diffs and passed checks.
// Usage: node iteration.mjs <start folder> <command> [arguments]. See references/state-format.md.
import { execFileSync } from 'node:child_process';
import { constants, copyFileSync, existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, isAbsolute, join, relative, resolve } from 'node:path';
import { approvedCopiesFolder, canonicalPath, checksum, findChangedTests, hasException, iterationFolder, readState, stateFile } from './state-file.mjs';

const [startArgument, command, ...parameters] = process.argv.slice(2);

function fail(message) {
  console.error(message);
  process.exit(1);
}

if (!startArgument || !command)
  fail('Usage: node iteration.mjs <start folder> <command> [arguments]');

const startFolder = resolve(startArgument);

const git = (repository, gitArguments, environment = {}) =>
  execFileSync('git', ['-C', repository, ...gitArguments], {
    encoding: 'utf8',
    env: { ...process.env, ...environment },
    maxBuffer: 1024 ** 3,
    stdio: ['ignore', 'pipe', 'pipe'],
  }).trimEnd();

const save = state => writeFileSync(stateFile(startFolder), JSON.stringify(state, null, 2) + '\n');

function activeState() {
  const state = readState(startFolder);
  return state ?? fail(`No iteration is active in ${startFolder}.`);
}

/** Path relative to the repository, with forward slashes. Accepts absolute paths and paths relative to the repository. */
function repositoryPath(state, file) {
  const fullPath = canonicalPath(isAbsolute(file) ? file : join(state.repository, file));
  const known = Object.keys(state.protectedTests).find(name => canonicalPath(join(state.repository, name)) === fullPath);

  if (known)
    return known;

  const path = relative(state.repository, isAbsolute(file) ? file : join(state.repository, file)).replaceAll('\\', '/');
  return path.startsWith('..') || isAbsolute(path) ? fail(`${file} is not in the repository ${state.repository}.`) : path;
}

/** The working folder as a git tree, with untracked files and without ignored ones. The real index is not touched. */
function snapshot(repository) {
  const temporaryFolder = mkdtempSync(join(tmpdir(), 'iteration-'));

  try {
    const index = join(temporaryFolder, 'index');
    const realIndex = resolve(repository, git(repository, ['rev-parse', '--git-path', 'index']));

    if (existsSync(realIndex))
      copyFileSync(realIndex, index);

    git(repository, ['add', '--all'], { GIT_INDEX_FILE: index });
    return git(repository, ['write-tree'], { GIT_INDEX_FILE: index });
  }
  finally {
    rmSync(temporaryFolder, { recursive: true, force: true });
  }
}

/** Fails when an approved test was changed without an exception. */
function requireUnchangedTests(state) {
  const changedTests = findChangedTests(state);

  if (changedTests.length > 0)
    fail(`Changed or deleted without an exception: ${changedTests.join(', ')}`);
}

const specFile = join(iterationFolder(startFolder), 'spec.md');

const commands = {
  start([repositoryArgument, name, kickoff]) {
    if (!repositoryArgument || !name)
      fail('Usage: start <repository> <iteration name> [<kickoff file>]');

    if (readState(startFolder))
      fail(`An iteration is already active: ${stateFile(startFolder)}.`);

    const repository = resolve(git(resolve(repositoryArgument), ['rev-parse', '--show-toplevel']));

    mkdirSync(iterationFolder(startFolder), { recursive: true });
    // Excludes this folder from git, wherever it is.
    writeFileSync(join(iterationFolder(startFolder), '.gitignore'), '*\n');
    const base = snapshot(repository);
    save({
      iteration: name, repository, kickoff: kickoff ? resolve(kickoff) : null, commands: { build: null, test: null, mutation: null },
      stage: 1, step: 0, steps: [], approvals: [],
      iterationBase: base, stepBase: base, lastReviewedTree: null, reviewer: null, reviewRounds: 0,
      protectedTests: {}, exceptions: [], passedChecks: {}, savedSpec: null,
    });
    console.log(`Started. Repository: ${repository}, snapshot: ${base}`);
  },

  step([number]) {
    const state = activeState();

    if (!Number.isInteger(Number(number)) || Number(number) < 1)
      fail('Usage: step <number>');

    // The protection of the previous step ends here.
    requireUnchangedTests(state);
    rmSync(approvedCopiesFolder(startFolder), { recursive: true, force: true });

    const stepBase = snapshot(state.repository);
    save({
      ...state, step: Number(number), stepBase, lastReviewedTree: null, reviewer: null, reviewRounds: 0,
      protectedTests: {}, exceptions: [],
    });
    console.log(`Step ${number}, snapshot: ${stepBase}`);
  },

  stage([stage]) {
    const state = activeState();
    const isNumber = /^\d+$/.test(stage ?? '') && Number(stage) >= 1 && Number(stage) <= 18;

    if (!isNumber && stage !== 'closing')
      fail('Usage: stage <1 to 18>|closing');

    save({ ...state, stage: isNumber ? Number(stage) : stage });
    console.log(`Stage: ${stage}`);
  },

  approve([gate, ...answerWords]) {
    const state = activeState();
    const answer = answerWords.join(' ');

    if (!gate || !answer)
      fail('Usage: approve <gate> <answer of the developer>');

    if (gate === 'step' && !state.steps.some(step => step.number === state.step))
      fail(`Step ${state.step} is not in "steps".`);

    save({
      ...state,
      steps: state.steps.map(step => gate === 'step' && step.number === state.step ? { ...step, approved: true } : step),
      approvals: [...state.approvals, { gate, step: state.step, answer }],
    });
    console.log(`Approved: ${gate}, step ${state.step}`);
  },

  review([reviewer, round]) {
    const state = activeState();

    if (!reviewer || !['1', '2'].includes(round))
      fail('Usage: review <agent ID> 1|2');

    save({ ...state, reviewer, reviewRounds: Number(round) });
    console.log(`Review round ${round}`);
  },

  diff([scope]) {
    const state = activeState();
    const bases = { iteration: state.iterationBase, step: state.stepBase, review: state.lastReviewedTree ?? state.stepBase };
    const base = bases[scope] ?? fail('Usage: diff step|review|iteration');
    const tree = snapshot(state.repository);
    const diffArguments = ['diff', '--no-color', '--no-ext-diff', '--find-renames'];
    const reviewsFolder = join(iterationFolder(startFolder), 'reviews');
    const diffFile = join(reviewsFolder, `step-${state.step}-${scope}-${tree.slice(0, 8)}.diff`);

    mkdirSync(reviewsFolder, { recursive: true });
    writeFileSync(diffFile, git(state.repository, [...diffArguments, base, tree]) + '\n');
    save({ ...state, lastReviewedTree: tree });
    console.log(`${diffFile}\n${git(state.repository, [...diffArguments, '--name-status', base, tree]) || 'No changes.'}`);
  },

  protect(files) {
    const state = activeState();

    if (files.length === 0)
      fail('Usage: protect <file> [<file> ...]');

    const names = files.map(file => repositoryPath(state, file));
    const missing = names.filter(name => !existsSync(join(state.repository, name)));
    const changed = findChangedTests(state).filter(name => names.includes(name));

    if (missing.length > 0)
      fail(`Not found: ${missing.join(', ')}`);

    if (changed.length > 0)
      fail(`Changed without an exception: ${changed.join(', ')}. Record the approved exception or restore the file first.`);

    for (const name of names) {
      const copy = join(approvedCopiesFolder(startFolder), name);
      mkdirSync(dirname(copy), { recursive: true });
      copyFileSync(join(state.repository, name), copy);
      state.protectedTests[name] = checksum(copy);
    }

    // The approved change is finished, so its exception ends.
    save({ ...state, exceptions: state.exceptions.filter(exception => !names.includes(exception.file)) });
    console.log(`Protected: ${names.join(', ')}`);
  },

  except([file, ...reasonWords]) {
    const state = activeState();
    const reason = reasonWords.join(' ');

    if (!file || !reason)
      fail('Usage: except <file> <reason>');

    const name = repositoryPath(state, file);

    if (!(name in state.protectedTests))
      fail(`${name} is not protected.`);

    if (!hasException(state, name))
      save({ ...state, exceptions: [...state.exceptions, { file: name, reason }] });

    console.log(`Exception: ${name}. Run "protect" for it after the change.`);
  },

  restore([file]) {
    const state = activeState();
    const name = file ? repositoryPath(state, file) : fail('Usage: restore <file>');

    if (!(name in state.protectedTests))
      fail(`${name} is not protected.`);

    const path = join(state.repository, name);
    mkdirSync(dirname(path), { recursive: true });
    copyFileSync(join(approvedCopiesFolder(startFolder), name), path);
    console.log(`Restored: ${name}`);
  },

  verify() {
    const state = activeState();
    requireUnchangedTests(state);

    const openExceptions = state.exceptions.map(exception => exception.file);
    console.log(`Unchanged: ${Object.keys(state.protectedTests).length - openExceptions.length}. Open exceptions: ${openExceptions.join(', ') || 'none'}`);
  },

  passed([check]) {
    const state = activeState();

    if (!check)
      fail('Usage: passed <check>');

    save({ ...state, passedChecks: { ...state.passedChecks, [check]: snapshot(state.repository) } });
    console.log(`Recorded: ${check}`);
  },

  checks() {
    const state = activeState();
    const tree = snapshot(state.repository);

    for (const [check, checkedTree] of Object.entries(state.passedChecks))
      console.log(`${check}, changed since it passed:\n${git(state.repository, ['diff', '--name-status', checkedTree, tree]) || 'nothing'}\n`);

    if (Object.keys(state.passedChecks).length === 0)
      console.log('No check is recorded.');
  },

  'save-spec'([number]) {
    const state = activeState();

    if (!/^\d+$/.test(number ?? ''))
      fail('Usage: save-spec <iteration number>');

    const target = join(state.repository, 'docs', 'iterations', `${number.padStart(2, '0')}-spec.md`);

    // Only the copy of this iteration may be replaced.
    if (existsSync(target) && target !== state.savedSpec)
      fail(`${target} already exists.`);

    mkdirSync(dirname(target), { recursive: true });
    copyFileSync(specFile, target, target === state.savedSpec ? 0 : constants.COPYFILE_EXCL);
    save({ ...state, savedSpec: target });
    console.log(`Saved: ${target}`);
  },

  finish() {
    const state = activeState();
    requireUnchangedTests(state);

    if (!state.savedSpec || !existsSync(state.savedSpec) || !readFileSync(state.savedSpec).equals(readFileSync(specFile)))
      fail('The current spec is not saved in the repository. Run "save-spec" first.');

    rmSync(iterationFolder(startFolder), { recursive: true, force: true });
    console.log('Finished. The iteration state was deleted.');
  },
};

if (!Object.hasOwn(commands, command))
  fail(`Unknown command: ${command}. Commands: ${Object.keys(commands).join(', ')}`);

try {
  commands[command](parameters);
}
catch (error) {
  fail(error.stderr?.trim() || error.message);
}
