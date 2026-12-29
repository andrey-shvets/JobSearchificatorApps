// Limits the git commands of the agent. Reading and "git add" run freely, "git commit -m" asks the developer, all others are blocked.
// A commit message must be exactly the one that the developer wrote or saw before the last answer, without unwanted text.
// It sees the text of the shell command only: not git calls inside a script file, and not a command name built from a variable.
// Exit code 2 blocks the command. Any other failure also blocks it ("onFailure" in settings.json).
import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

const input = JSON.parse(readFileSync(0, 'utf8'));
const script = input.tool_input?.command ?? '';

if (!/git/i.test(script))
  process.exit(0);

const isPowerShell = input.tool_name === 'PowerShell';
const escapeCharacter = isPowerShell ? '`' : '\\';

/** All simple commands of a shell script as lists of words, including those in $(...) and in double quotes. */
function parse(text) {
  const commands = [];
  let position = 0;

  function readCommands(isSubstitution) {
    let words = [];
    let word = null;
    let heredocs = [];
    const append = part => { word = (word ?? '') + part; };
    const endWord = () => { if (word !== null) words.push(word); word = null; };
    const endCommand = () => { endWord(); if (words.length > 0) commands.push(words); words = []; };

    const readSubstitution = () => { position += 2; readCommands(true); append('$()'); };

    while (position < text.length) {
      const character = text[position];
      const next = text[position + 1];

      if (isPowerShell && character === '@' && /^@(['"])\r?\n/.test(text.slice(position, position + 4))) {
        const end = text.indexOf(`\n${next}@`, position);
        append(text.slice(position + 2, end < 0 ? text.length : end));
        position = end < 0 ? text.length : end + 3;
      }
      else if (character === escapeCharacter) {
        if (next === '\n' || next === '\r') position += text.startsWith('\r\n', position + 1) ? 3 : 2;
        else { append(next ?? ''); position += 2; }
      }
      else if (character === "'") {
        const end = text.indexOf("'", position + 1);
        append(text.slice(position + 1, end < 0 ? text.length : end));
        position = end < 0 ? text.length : end + 1;
      }
      else if (character === '"') {
        append('');
        position++;
        while (position < text.length && text[position] !== '"') {
          if (text[position] === escapeCharacter) { append(text[position + 1] ?? ''); position += 2; }
          else if (text.startsWith('$(', position)) readSubstitution();
          else if (!isPowerShell && text[position] === '`') readBackticks();
          else append(text[position++]);
        }
        position++;
      }
      else if (text.startsWith('$(', position)) readSubstitution();
      else if (!isPowerShell && character === '`') readBackticks();
      else if (character === '#' && word === null) {
        while (position < text.length && text[position] !== '\n') position++;
      }
      else if (!isPowerShell && text.startsWith('<<<', position)) { endWord(); position += 3; }
      else if (!isPowerShell && /^<<-?\s*(['"]?)[\w-]+\1/.test(text.slice(position))) {
        const [marker, , delimiter] = /^<<-?\s*(['"]?)([\w-]+)\1/.exec(text.slice(position));
        endWord();
        heredocs.push({ delimiter, words });
        position += marker.length;
      }
      else if (character === '\n') {
        endCommand();
        position++;
        for (const heredoc of heredocs) {
          const body = [];
          while (position < text.length) {
            const end = text.indexOf('\n', position);
            const line = text.slice(position, end < 0 ? text.length : end);
            position = end < 0 ? text.length : end + 1;
            if (line.trim() === heredoc.delimiter) break;
            body.push(line);
          }
          // The input of a shell is a script too. The array is already in "commands".
          heredoc.words.push(body.join('\n'));
        }
        heredocs = [];
      }
      else if (character === ')' && isSubstitution) { endCommand(); position++; return; }
      else if (character === '&' && (text[position - 1] === '>' || next === '>')) { append(character); position++; }
      else if (';|&()'.includes(character) || (isPowerShell && '{}'.includes(character))) { endCommand(); position++; }
      else if (/\s/.test(character)) { endWord(); position++; }
      else { append(character); position++; }
    }

    endCommand();

    function readBackticks() {
      const end = text.indexOf('`', position + 1);
      commands.push(...parse(text.slice(position + 1, end < 0 ? text.length : end)));
      append('$()');
      position = end < 0 ? text.length : end + 1;
    }
  }

  readCommands(false);
  return commands;
}

const programName = word => word.replaceAll('\\', '/').split('/').pop().replace(/\.(exe|cmd)$/i, '').toLowerCase();

const KEYWORDS = new Set(['if', 'then', 'else', 'elif', 'do', 'while', 'until', '!', '{', '}', 'time']);
const SHELLS = new Set(['bash', 'sh', 'zsh', 'dash', 'pwsh', 'powershell', 'cmd', 'wsl', 'eval', 'iex', 'invoke-expression']);
const WRAPPERS = new Set(['env', 'command', 'builtin', 'exec', 'nohup', 'sudo', 'xargs', 'timeout', 'nice', 'stdbuf', 'winpty', 'find', 'start', 'start-process', 'saps']);

/** Argument lists of all git calls in a script. */
function findGitCalls(text, depth = 0) {
  if (depth > 5)
    return [['too deeply nested']];

  return parse(text).flatMap(words => {
    const start = words.findIndex(word => !KEYWORDS.has(word) && !/^\w+=/.test(word));

    if (start < 0)
      return [];

    const program = programName(words[start]);
    const parameters = words.slice(start + 1);

    if (program === 'git')
      return [parameters];

    if (!SHELLS.has(program) && !WRAPPERS.has(program))
      return [];

    const inner = parameters.findIndex(word => programName(word) === 'git');
    const calls = inner < 0 ? [] : [parameters.slice(inner + 1)];
    const nestedShell = parameters.findIndex(word => SHELLS.has(programName(word)));
    const scripts = SHELLS.has(program) ? parameters : nestedShell < 0 ? [] : parameters.slice(nestedShell + 1);
    return [...calls, ...scripts.filter(word => /git\s/i.test(word)).flatMap(word => findGitCalls(word, depth + 1))];
  });
}

const READ_ONLY = new Set(['status', 'diff', 'log', 'show', 'blame', 'grep', 'ls-files', 'ls-tree', 'ls-remote', 'rev-parse', 'rev-list',
  'describe', 'shortlog', 'cat-file', 'merge-base', 'name-rev', 'diff-tree', 'diff-index', 'diff-files', 'for-each-ref', 'show-ref',
  'check-ignore', 'check-attr', 'count-objects', 'range-diff', 'cherry', 'whatchanged', 'version']);

// Without one of these, a name after "git branch" or "git tag" creates a branch or a tag.
const LISTING = /^(--list|-l|--(no-)?merged|--(no-)?contains|--points-at)(=|$)/;
const LIST_OPTIONS = /^(-a|-r|-v|-vv|-i|-n\d*|--all|--remotes|--verbose|--show-current|--ignore-case|--(no-)?column|--(no-)?color|--sort|--format)(=|$)/;

const onlyLists = parameters =>
  parameters.every(word => LISTING.test(word) || LIST_OPTIONS.test(word) || (!word.startsWith('-') && parameters.some(other => LISTING.test(other))));

/** Commands that read or write, depending on their arguments. */
const READS_WHEN = {
  branch: onlyLists,
  tag: onlyLists,
  stash: ([action]) => ['list', 'show'].includes(action),
  reflog: ([action]) => action === undefined || action === 'show',
  remote: ([action]) => [undefined, '-v', '--verbose', 'show', 'get-url'].includes(action),
  worktree: ([action]) => action === 'list',
  submodule: ([action]) => ['status', 'summary'].includes(action),
  config: parameters => {
    const [action] = parameters.filter(word => !['--global', '--local', '--system', '--show-origin', '--show-scope'].includes(word));
    return ['--get', '--get-all', '--get-regexp', '--list', '-l', 'get', 'list'].includes(action);
  },
};

// Options of reading commands that write a file or start a program.
const UNSAFE_OPTION = /^(--ou(t(p(ut?)?)?)?(=|$)|-O|--open-files-in-pager|--ext-diff)/;

/** Only messages, nothing that changes an earlier commit or skips the checks. */
function hasOnlyMessages(parameters) {
  for (let index = 0; index < parameters.length; index++) {
    if (['-m', '--message'].includes(parameters[index])) index++;
    else if (!/^(-m.|--message=)/.test(parameters[index]) && !['-q', '--quiet'].includes(parameters[index])) return false;
  }
  return parameters.length > 0;
}

/** The complete message of "git commit". Git separates several "-m" by an empty line. */
function commitMessage(parameters) {
  const messages = [];
  for (let index = 0; index < parameters.length; index++) {
    if (['-m', '--message'].includes(parameters[index])) messages.push(parameters[++index] ?? '');
    else if (/^(-m.|--message=)/.test(parameters[index])) messages.push(parameters[index].replace(/^(-m|--message=)/, ''));
  }
  return messages.join('\n\n').replaceAll('\r\n', '\n').trim();
}

const UNWANTED_TEXT = /co-authored-by|generated with|\biteration\b|\bstep \d/i;

/** What the developer wrote, and what the agent showed before the developer's last message. */
function textsSeenByDeveloper(transcriptFile) {
  const entries = readFileSync(transcriptFile, 'utf8').split('\n').filter(line => line.trim()).map(line => JSON.parse(line));
  // A message that the developer sends while the agent works is stored as an attachment.
  const isSentDuringWork = ({ type, attachment }) => type === 'attachment' && attachment?.type === 'queued_command' && attachment.origin?.kind === 'human';
  const isFromDeveloper = entry => isSentDuringWork(entry) || (entry.type === 'user' && entry.origin?.kind === 'human' && !entry.isMeta);
  const textOf = entry => {
    const content = isSentDuringWork(entry) ? entry.attachment.prompt : entry.message.content;
    return typeof content === 'string' ? content : content.filter(part => part.type === 'text').map(part => part.text).join('\n');
  };

  return entries
    .slice(0, entries.findLastIndex(isFromDeveloper) + 1)
    .filter(entry => isFromDeveloper(entry) || (entry.type === 'assistant' && !entry.isSidechain))
    .map(entry => textOf(entry).replaceAll('\r\n', '\n'));
}

/** Returns why a commit message is not allowed, or null. */
function problemWithMessage(message) {
  if (!message)
    return 'the commit message is empty';

  const unwanted = UNWANTED_TEXT.exec(message);

  if (unwanted)
    return `the commit message contains "${unwanted[0]}"`;

  let texts;
  try { texts = textsSeenByDeveloper(input.transcript_path); }
  catch (error) { return `the commit message cannot be compared with the approved one (${error.message})`; }

  // Whole lines, or text in backticks: a part of an approved message is not the approved message.
  const isSeen = texts.some(text => text.includes(`\`${message}\``) || `\n${text}\n`.includes(`\n${message}\n`));
  return isSeen ? null : 'the commit message is not exactly one that the developer wrote or saw before the last answer';
}

function aliasValue(name, folder) {
  try {
    return execFileSync('git', ['-C', folder, 'config', '--get', `alias.${name}`], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim();
  }
  catch {
    return null;
  }
}

/** Returns "allow", "ask" or "block". */
function judge(parameters, folder, depth = 0) {
  const rest = [...parameters];

  while (rest[0]?.startsWith('-')) {
    const option = rest.shift();

    if (['--version', '--help', '-h'].includes(option)) return 'allow';
    if (option === '-C') folder = resolve(folder, rest.shift() ?? '');
    else if (option === '-c') { if (!/^(color\.|core\.quotepath=)/i.test(rest.shift() ?? '')) return 'block'; }
    else if (!['--no-pager', '--no-optional-locks', '--literal-pathspecs'].includes(option)) return 'block';
  }

  const command = rest.shift();
  // Redirections are not arguments of git.
  const target = rest.findIndex(word => /^(\d|&)?>{1,2}$/.test(word));
  if (target >= 0) rest.splice(target, 2);
  const words = rest.filter(word => !/^(\d|&)?>/.test(word));

  if (command === undefined || command === 'add') return 'allow';
  if (command === 'commit') return hasOnlyMessages(words) ? 'ask' : 'block';
  if (READ_ONLY.has(command)) return words.some(word => UNSAFE_OPTION.test(word)) ? 'block' : 'allow';
  if (Object.hasOwn(READS_WHEN, command)) return READS_WHEN[command](words) ? 'allow' : 'block';

  const alias = /^[\w-]+$/.test(command) && depth < 5 ? aliasValue(command, folder) : null;
  // "!" starts a shell command.
  if (!alias || alias.startsWith('!')) return 'block';
  return judge([...(parse(alias)[0] ?? []), ...words], folder, depth + 1);
}

const calls = findGitCalls(script).map(parameters => ({ parameters, verdict: judge(parameters, input.cwd ?? process.cwd()) }));
const blocked = calls.find(call => call.verdict === 'block');

if (blocked) {
  console.error(`Blocked: git ${blocked.parameters.slice(0, 4).join(' ')}. Allowed: commands that only read, "git add", and "git commit -m" with the developer's approval. If another git command is needed, ask the developer to run it.`);
  process.exit(2);
}

const commits = calls.filter(call => call.verdict === 'ask');

for (const { parameters } of commits) {
  const problem = problemWithMessage(commitMessage(parameters));

  if (problem) {
    console.error(`Blocked: ${problem}. Show the exact message to the developer and wait for the answer.`);
    process.exit(2);
  }
}

if (commits.length > 0)
  console.log(JSON.stringify({ hookSpecificOutput: { hookEventName: 'PreToolUse', permissionDecision: 'ask', permissionDecisionReason: 'A commit needs your approval.' } }));
