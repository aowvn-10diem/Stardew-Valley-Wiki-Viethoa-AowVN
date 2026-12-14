
# --- Wiki Stardew: MediaWiki dung RIENG de render thu/dung site tinh (khong phai production) ---
wfLoadExtension( 'ParserFunctions' );
wfLoadExtension( 'Cite' );
wfLoadExtension( 'Scribunto' );
wfLoadExtension( 'SyntaxHighlight_GeSHi' );
wfLoadExtension( 'ImageMap' );
wfLoadExtension( 'TemplateData' );
wfLoadExtension( 'TemplateStyles' );          # clone them: noi dung kieu 'sanitized-css'
wfLoadExtension( 'Arrays' );                  # clone them
wfLoadExtension( 'LabeledSectionTransclusion' ); # clone them: #lst/#lsth
$wgScribuntoDefaultEngine = 'luastandalone';
$wgPFEnableStringFunctions = true;
$wgUseInstantCommons = false;
$wgMainCacheType = CACHE_NONE;
$wgParserCacheType = CACHE_NONE;
$wgMaxArticleSize = 4096;
