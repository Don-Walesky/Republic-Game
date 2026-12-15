// Render three phase-aligned arrangements of the presidential theme at 80 bpm.
// Run with node Tools/compose-office.cjs, then import the assets in Godot.
const fs = require("node:fs");
const root = __dirname + "/../client/godot/assets/music";
fs.mkdirSync(root, {recursive: true});
const rate = 22050, beat = 0.75, length = rate * 32 * beat;
const bass = [38, 34, 41, 36, 38, 34, 31, 33];
const melody = [69,72,74,76,77,74,72,69,65,69,72,76,79,76,72,67,
                69,74,77,81,82,77,74,70,67,70,74,77,76,73,69,64];
for (const mode of ["study","crisis","election"]) {
    const mix = new Float32Array(length);
    function note(midi, at, duration, gain, attack, bell = false, panDelay = 0) {
        const omega = Math.PI * 2 * 440 * 2 ** ((midi - 69) / 12);
        for (let i = 0; i < rate * duration; i++) {
            const t = i / rate;
            const envelope = Math.min(1, t / attack) * (1 - t / duration) ** (bell ? 3 : 1.5);
            const phase = omega * t + Math.sin(31 * t) * 0.013;
            const wave = Math.sin(phase) + 0.28 * Math.sin(2.001 * phase) +
                0.11 * Math.sin(3.004 * phase) + 0.06 * Math.sin(4.02 * phase);
            mix[(Math.round((at * beat + panDelay) * rate) + i) % length] += wave * gain * envelope;
        }
    }
    bass.forEach((base, bar) => {
        const start = bar * 4;
        const third = [3,4,4,4,3,4,3,4][bar];
        note(base, start, 4.4, .21, .25);
        for (const shift of [12, 19, 12 + third]) note(base + shift, start, 5, .076, .58);
        for (let step = 0; step < 4; step++) {
            const m = melody[bar * 4 + step];
            if (mode !== "crisis" && (step !== 1 || mode === "election")) {
                note(m, start + step, 2.8, .14, .012, true);
                note(m, start + step, 2.8, .035, .04, true, .39);
            }
            if (mode !== "study") {
                note(base + 12, start + step, .5, .14, .022, true);
                note(base + (mode === "crisis" ? 13 : 19), start + step + .5, .42, .075, .015, true);
            }
            if (mode === "election") note(m - 12, start + step, .84, .10, .12);
        }
    });
    const wav = Buffer.alloc(44 + length * 2);
    wav.write("RIFF"); wav.writeUInt32LE(wav.length - 8, 4); wav.write("WAVEfmt ", 8);
    wav.writeUInt32LE(16, 16); wav.writeUInt16LE(1, 20); wav.writeUInt16LE(1, 22);
    wav.writeUInt32LE(rate, 24); wav.writeUInt32LE(rate * 2, 28); wav.writeUInt16LE(2, 32);
    wav.writeUInt16LE(16, 34); wav.write("data", 36); wav.writeUInt32LE(length * 2, 40);
    mix.forEach((sample, i) => wav.writeInt16LE(Math.round(29000 * Math.tanh(sample)), 44 + i * 2));
    fs.writeFileSync(root + "/" + mode + ".wav", wav);
}
