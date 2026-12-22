<script lang="ts">
  // The prompt is from docs/beta-start.md. The results are real output for the starter game with seed 17.
</script>

<div class="log">
  <p class="ask">
    Run with seed 17. Change RescueRange from 1 to 2 and run again. Compare the
    two runs and explain the first difference.
  </p>
  <ol>
    <li>
      <b>run</b>
      <pre>{`{"seed": 17, "verify": true}`}
<i>verified, 3 of 3 rescued</i></pre>
    </li>
    <li>
      <b>edit</b>
      <pre><del>- const int RescueRange = 1;</del>
<ins>+ const int RescueRange = 2;</ins></pre>
    </li>
    <li>
      <b>run</b>
      <pre>{`{"seed": 17, "verify": true}`}
<i>verified, 3 of 3 rescued</i></pre>
    </li>
    <li>
      <b>compare</b>
      <pre>{`{"tick": 15, "objectId": "goal",
 "field": "rescued", "expected": 0, "actual": 1}`}</pre>
    </li>
  </ol>
</div>
<div class="shots">
  <figure>
    <img
      src="images/range-1.webp"
      width="1280"
      height="720"
      loading="lazy"
      alt="The boat is two tiles from a duck. The sign reads Closer and no duck is rescued."
    />
    <figcaption>RescueRange 1. The duck is too far away.</figcaption>
  </figure>
  <figure>
    <img
      src="images/range-2.webp"
      width="1280"
      height="720"
      loading="lazy"
      alt="The same moment with the longer range. The duck is gone and the sign reads Saved."
    />
    <figcaption>RescueRange 2. The same input saves it.</figcaption>
  </figure>
</div>

<style>
  .log {
    background: var(--ink);
    color: var(--paper);
    padding: clamp(20px, 2.6vw, 44px);
  }
  .ask {
    font-size: clamp(18px, 1.5vw, 24px);
    line-height: 1.35;
    font-weight: 550;
    padding-bottom: 22px;
    border-bottom: 1px solid #ffffff3a;
  }
  ol {
    display: grid;
    grid-template-columns: 1fr 1.1fr 1fr 1.6fr;
    gap: 22px clamp(20px, 2.5vw, 40px);
    padding-top: 22px;
  }
  li {
    min-width: 0;
  }
  b {
    font-weight: 650;
    color: var(--green);
  }
  pre {
    white-space: pre-wrap;
    font-size: 13px;
    line-height: 1.75;
  }
  i {
    font-style: normal;
    color: #b8c2ad;
  }
  del,
  ins {
    text-decoration: none;
  }
  del {
    color: #ff9d86;
  }
  ins {
    color: var(--green);
  }
  .shots {
    display: grid;
    grid-template-columns: 1fr 1fr;
    gap: 22px clamp(16px, 2vw, 32px);
  }
  .shots img {
    width: 100%;
    height: auto;
  }
  figcaption {
    padding-top: 8px;
    font-weight: 550;
  }
  @media (max-width: 1100px) {
    ol {
      grid-template-columns: 1fr 1fr;
    }
  }
  @media (max-width: 640px) {
    ol,
    .shots {
      grid-template-columns: 1fr;
    }
    pre {
      font-size: 12px;
    }
  }
</style>
