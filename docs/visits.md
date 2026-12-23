# What we count

We want to know which pages help people, so we count visits with [Umami](https://github.com/umami-software/umami), an
open-source tool on our own server. The connection to it goes through Cloudflare.

## We keep

- the page, the time and the page you came from
- your country, region and city, worked out from your IP address
- your browser, system, type of device, screen size and language
- which tag you move to, or open, in a graph

Our server uses your IP address to tell one visit from another, but does not keep it in the statistics.

## We do not

- set cookies
- keep the words you search for on this site
- show advertising, or give the statistics to anyone

## You do not want to be counted?

<button type="button" class="md-button" id="sdts-visits-switch" hidden>Do not count me</button>
<span id="sdts-visits-state" role="status"></span>

The button keeps your choice in this browser only. We also do not count a browser that sends "Do Not Track".
