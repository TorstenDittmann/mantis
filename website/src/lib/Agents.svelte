<div class="shots">
  <figure>
    <img
      src="images/range-1.webp"
      width="750"
      height="750"
      loading="lazy"
      alt="The boat is two tiles from a duck. The sign reads Closer and no duck is rescued."
    />
    <figcaption>Before: the duck is out of reach.</figcaption>
  </figure>
  <figure>
    <img
      src="images/range-2.webp"
      width="750"
      height="750"
      loading="lazy"
      alt="The same moment with the longer range. The duck is gone and the sign reads Saved."
    />
    <figcaption>After: the same move saves it.</figcaption>
  </figure>
</div>

<style>
  .shots {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: clamp(12px, 1.6vw, 20px);
  }
  img {
    width: 100%;
    height: auto;
    aspect-ratio: 1;
    object-fit: cover;
    border-radius: 6px;
  }
  figcaption {
    padding-top: 12px;
    font-size: 16px;
    color: var(--muted);
  }
</style>
