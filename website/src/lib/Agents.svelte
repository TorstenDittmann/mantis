<figure>
  <img
    src="images/views.webp"
    srcset="images/views-small.webp 1280w, images/views.webp 2400w"
    sizes="min(1200px, 100vw)"
    width="2400"
    height="1350"
    loading="lazy"
    alt="A town square split into four strips: the finished frame, the distance to everything, the plain colors and the direction each surface faces"
  />
  <figcaption aria-hidden="true">
    <span>Frame</span>
    <span>Distance</span>
    <span>Color</span>
    <span>Direction</span>
  </figcaption>
</figure>

<style>
  img {
    width: 100%;
    height: auto;
    border-radius: 6px;
  }
  figcaption {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    margin-top: 14px;
    font-size: clamp(14px, 1.4vw, 17px);
    color: var(--muted);
  }
</style>
