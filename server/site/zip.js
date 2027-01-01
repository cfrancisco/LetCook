// A .zip without compression, enough for text files: every system opens it, and it needs no library.

const CRC_TABLE = Uint32Array.from({ length: 256 }, (_, n) => {
  for (let bit = 0; bit < 8; bit++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1;
  return n;
});

function crc32(bytes) {
  let crc = 0xffffffff;
  for (const byte of bytes) crc = CRC_TABLE[(crc ^ byte) & 0xff] ^ (crc >>> 8);
  return (crc ^ 0xffffffff) >>> 0;
}

/** The parts of a .zip with these { name, text } files, ready for a Blob. */
export function zip(files, now = new Date()) {
  const encoder = new TextEncoder();
  const time = (now.getHours() << 11) | (now.getMinutes() << 5) | (now.getSeconds() >> 1);
  const date = ((now.getFullYear() - 1980) << 9) | ((now.getMonth() + 1) << 5) | now.getDate();
  const parts = [];
  const directory = [];
  let offset = 0;

  for (const file of files) {
    const name = encoder.encode(file.name);
    const content = encoder.encode(file.text);
    // Shared by the two records: version, UTF-8 names, no compression, time, date, crc, sizes, name.
    const common = [[20, 2], [0x0800, 2], [0, 2], [time, 2], [date, 2], [crc32(content), 4], [content.length, 4],
      [content.length, 4], [name.length, 2], [0, 2]];
    const header = record([[0x04034b50, 4], ...common]);
    parts.push(header, name, content);
    directory.push(record([[0x02014b50, 4], [20, 2], ...common, [0, 2], [0, 2], [0, 2], [0, 4], [offset, 4]]), name);
    offset += header.length + name.length + content.length;
  }

  const directorySize = directory.reduce((size, part) => size + part.length, 0);
  const end = record([[0x06054b50, 4], [0, 2], [0, 2], [files.length, 2], [files.length, 2], [directorySize, 4],
    [offset, 4], [0, 2]]);
  return [...parts, ...directory, end];
}

function record(fields) {
  const bytes = new Uint8Array(fields.reduce((size, [, length]) => size + length, 0));
  const view = new DataView(bytes.buffer);
  let position = 0;
  for (const [value, length] of fields) {
    if (length === 2) view.setUint16(position, value, true);
    else view.setUint32(position, value, true);
    position += length;
  }
  return bytes;
}
