const { spawnSync } = require('node:child_process');

const powerShell = process.platform === 'win32' ? 'powershell.exe' : 'pwsh';
const result = spawnSync(powerShell, ['-NoProfile', '-File', ...process.argv.slice(2)], {
    stdio: 'inherit',
});

if (result.error) {
    console.error(`Could not start ${powerShell}: ${result.error.message}`);
}

process.exitCode = result.status ?? 1;
