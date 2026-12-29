// Protects approved tests from the moment their checksums are recorded until the next step starts or the iteration is closed.
//   before-edit: blocks the edit tools on a protected file.
//   after-shell: reports protected files that a shell command changed. It cannot prevent the change.
// Exit code 2 blocks the edit, or passes the message to Claude. Any other failure also blocks an edit ("onFailure" in settings.json).
import { readFileSync } from 'node:fs';
import { join, sep } from 'node:path';
import { approvedCopiesFolder, canonicalPath, findChangedTests, hasException, readState, stateFile } from '../skills/start-iteration/scripts/state-file.mjs';

function stop(message) {
  console.error(message);
  process.exit(2);
}

const mode = process.argv[2];
const startFolder = process.env.CLAUDE_PROJECT_DIR;

if (!startFolder)
  throw new Error('CLAUDE_PROJECT_DIR is not set.');

const toolInput = JSON.parse(readFileSync(0, 'utf8')).tool_input ?? {};
const editedPath = toolInput.file_path ?? toolInput.notebook_path;
const editedFile = editedPath && canonicalPath(editedPath);

let state;

try {
  state = readState(startFolder);
}
catch (error) {
  // The state file itself stays editable, so that it can be repaired.
  if (mode === 'before-edit' && editedFile === canonicalPath(stateFile(startFolder)))
    process.exit(0);

  stop(`The iteration state ${stateFile(startFolder)} cannot be read, so approved tests cannot be protected. Repair it first. ${error.message}`);
}

if (!state)
  process.exit(0);

if (mode === 'before-edit') {
  if (!editedFile)
    process.exit(0);

  if (editedFile.startsWith(canonicalPath(approvedCopiesFolder(startFolder)) + sep))
    stop('Blocked: this folder holds the approved copies of the tests.');

  const protectedFile = Object.keys(state.protectedTests ?? {}).find(file => canonicalPath(join(state.repository, file)) === editedFile);

  if (protectedFile && !hasException(state, protectedFile))
    stop(`Blocked: ${protectedFile} is an approved test file. Tell the developer why it has to change and wait for approval. Then record an exception for this file. New tests can go into a new file.`);
}
else {
  const changedTests = findChangedTests(state);

  if (changedTests.length > 0)
    stop(`Approved test files were changed or deleted without an exception: ${changedTests.join(', ')}. Tell the developer. Restore them with the "restore" command, or ask for approval of the change.`);
}
