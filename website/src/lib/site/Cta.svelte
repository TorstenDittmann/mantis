<script lang="ts">
  import { RELEASE, VERSION } from "#lib/site.ts";
  import { picture } from "./media";
</script>

<section class="cta">
  <div class="w">
    <div class="cb">
      <img src={picture("wild-ridge")} alt="" loading="lazy" />
      <div>
        <h2>Start with the beta</h2>
        <p>
          Free and open source. Runs on Windows, macOS and Linux, and exports to
          the browser.
        </p>
        <div class="acts">
          <a class="btn inv" href="start.html">Get started</a>
          <a class="lk" href={RELEASE}>Download {VERSION}</a>
        </div>
      </div>
    </div>
  </div>
</section>
