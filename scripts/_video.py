"""The embedded YouTube player, shared by the documentation generators."""
from __future__ import annotations


def player(video_id: str, title: str, start: int = 0) -> str:
    return (f'<iframe src="https://www.youtube-nocookie.com/embed/{video_id}?start={start}" title="{title}" '
            'loading="lazy" referrerpolicy="strict-origin-when-cross-origin" '
            'allow="encrypted-media; picture-in-picture" allowfullscreen></iframe>')
