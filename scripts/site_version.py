"""Gives the footer of the site the version of the standard (a hook of MkDocs, which loads only Python)."""
from __future__ import annotations

import pathlib
from typing import TYPE_CHECKING

import yaml

if TYPE_CHECKING:
    from mkdocs.config.defaults import MkDocsConfig

FIELDS = pathlib.Path(__file__).resolve().parent.parent / "data" / "fields.yaml"


def on_config(config: MkDocsConfig) -> MkDocsConfig:
    version = yaml.safe_load(FIELDS.read_text(encoding="utf-8")).get("version")
    if not isinstance(version, str) or not version.strip():
        raise ValueError(f"{FIELDS}: 'version' must be a text such as 0.4.0-draft, found {version!r}")
    config.extra["standard_version"] = version
    return config
