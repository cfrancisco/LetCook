-- The two files of each session, and the fields of the list, which the server reads from the config.
CREATE TABLE sessoes (
  session_id TEXT PRIMARY KEY,
  participant_code TEXT NOT NULL,
  link_config TEXT,             -- NULL: the configuration embedded in the game
  game_version TEXT NOT NULL,
  test INTEGER NOT NULL CHECK (test IN (0, 1)),
  complete INTEGER NOT NULL CHECK (complete IN (0, 1)),
  last_level INTEGER,           -- 0 is the training; NULL: stopped before it
  started_at TEXT NOT NULL,     -- the participant's clock, with its offset
  ended_at TEXT,
  criada_em TEXT NOT NULL,      -- the server's clock, in UTC
  atualizada_em TEXT NOT NULL,
  -- Last, so the list is read without loading them.
  levels_csv TEXT NOT NULL,
  config_json TEXT NOT NULL
);

CREATE TABLE pesquisadores (
  nome TEXT PRIMARY KEY COLLATE NOCASE,
  senha_hash TEXT NOT NULL UNIQUE,
  criada_em TEXT NOT NULL,
  desligada_em TEXT
);

CREATE TABLE configuracoes (
  nome TEXT PRIMARY KEY,        -- the one in the link: configuracao-adriana-1
  conteudo TEXT NOT NULL,       -- the file, as the page wrote it
  publicada_por TEXT NOT NULL,
  publicada_em TEXT NOT NULL
);
