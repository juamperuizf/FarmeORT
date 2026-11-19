import{$ as k,$b as y,Da as u,Ea as P,Ha as T,Ic as F,Na as m,Nb as z,Oa as W,Pc as L,Qa as q,Rc as G,Sc as H,T as S,Ub as V,V as C,Va as g,Vb as h,Wa as i,X as v,Xa as a,Ya as p,aa as w,ba as b,ca as M,cb as _,db as D,fb as O,fc as j,hb as d,lb as R,mb as A,nb as B,qa as E,rb as N,sb as f,ta as o,tb as I,ub as Q,vb as s,wb as x}from"./chunk-TG6FFOTO.js";var X=["determinateSpinner"];function Y(r,l){if(r&1&&(b(),i(0,"svg",11),p(1,"circle",12),a()),r&2){let e=d();m("viewBox",e._viewBox()),o(),f("stroke-dasharray",e._strokeCircumference(),"px")("stroke-dashoffset",e._strokeCircumference()/2,"px")("stroke-width",e._circleStrokeWidth(),"%"),m("r",e._circleRadius())}}var ee=new C("mat-progress-spinner-default-options",{providedIn:"root",factory:()=>({diameter:$})}),$=100,re=10,K=(()=>{class r{_elementRef=v(E);_noopAnimations;get color(){return this._color||this._defaultColor}set color(e){this._color=e}_color;_defaultColor="primary";_determinateCircle;constructor(){let e=v(ee),n=F(),t=this._elementRef.nativeElement;this._noopAnimations=n==="di-disabled"&&!!e&&!e._forceAnimations,this.mode=t.nodeName.toLowerCase()==="mat-spinner"?"indeterminate":"determinate",!this._noopAnimations&&n==="reduced-motion"&&t.classList.add("mat-progress-spinner-reduced-motion"),e&&(e.color&&(this.color=this._defaultColor=e.color),e.diameter&&(this.diameter=e.diameter),e.strokeWidth&&(this.strokeWidth=e.strokeWidth))}mode;get value(){return this.mode==="determinate"?this._value:0}set value(e){this._value=Math.max(0,Math.min(100,e||0))}_value=0;get diameter(){return this._diameter}set diameter(e){this._diameter=e||0}_diameter=$;get strokeWidth(){return this._strokeWidth??this.diameter/10}set strokeWidth(e){this._strokeWidth=e||0}_strokeWidth;_circleRadius(){return(this.diameter-re)/2}_viewBox(){let e=this._circleRadius()*2+this.strokeWidth;return`0 0 ${e} ${e}`}_strokeCircumference(){return 2*Math.PI*this._circleRadius()}_strokeDashOffset(){return this.mode==="determinate"?this._strokeCircumference()*(100-this._value)/100:null}_circleStrokeWidth(){return this.strokeWidth/this.diameter*100}static \u0275fac=function(n){return new(n||r)};static \u0275cmp=u({type:r,selectors:[["mat-progress-spinner"],["mat-spinner"]],viewQuery:function(n,t){if(n&1&&R(X,5),n&2){let c;A(c=B())&&(t._determinateCircle=c.first)}},hostAttrs:["role","progressbar","tabindex","-1",1,"mat-mdc-progress-spinner","mdc-circular-progress"],hostVars:18,hostBindings:function(n,t){n&2&&(m("aria-valuemin",0)("aria-valuemax",100)("aria-valuenow",t.mode==="determinate"?t.value:null)("mode",t.mode),Q("mat-"+t.color),f("width",t.diameter,"px")("height",t.diameter,"px")("--mat-progress-spinner-size",t.diameter+"px")("--mat-progress-spinner-active-indicator-width",t.diameter+"px"),I("_mat-animation-noopable",t._noopAnimations)("mdc-circular-progress--indeterminate",t.mode==="indeterminate"))},inputs:{color:"color",mode:"mode",value:[2,"value","value",y],diameter:[2,"diameter","diameter",y],strokeWidth:[2,"strokeWidth","strokeWidth",y]},exportAs:["matProgressSpinner"],decls:14,vars:11,consts:[["circle",""],["determinateSpinner",""],["aria-hidden","true",1,"mdc-circular-progress__determinate-container"],["xmlns","http://www.w3.org/2000/svg","focusable","false",1,"mdc-circular-progress__determinate-circle-graphic"],["cx","50%","cy","50%",1,"mdc-circular-progress__determinate-circle"],["aria-hidden","true",1,"mdc-circular-progress__indeterminate-container"],[1,"mdc-circular-progress__spinner-layer"],[1,"mdc-circular-progress__circle-clipper","mdc-circular-progress__circle-left"],[3,"ngTemplateOutlet"],[1,"mdc-circular-progress__gap-patch"],[1,"mdc-circular-progress__circle-clipper","mdc-circular-progress__circle-right"],["xmlns","http://www.w3.org/2000/svg","focusable","false",1,"mdc-circular-progress__indeterminate-circle-graphic"],["cx","50%","cy","50%"]],template:function(n,t){if(n&1&&(T(0,Y,2,8,"ng-template",null,0,z),i(2,"div",2,1),b(),i(4,"svg",3),p(5,"circle",4),a()(),M(),i(6,"div",5)(7,"div",6)(8,"div",7),_(9,8),a(),i(10,"div",9),_(11,8),a(),i(12,"div",10),_(13,8),a()()()),n&2){let c=N(1);o(4),m("viewBox",t._viewBox()),o(),f("stroke-dasharray",t._strokeCircumference(),"px")("stroke-dashoffset",t._strokeDashOffset(),"px")("stroke-width",t._circleStrokeWidth(),"%"),m("r",t._circleRadius()),o(4),g("ngTemplateOutlet",c),o(2),g("ngTemplateOutlet",c),o(2),g("ngTemplateOutlet",c)}},dependencies:[j],styles:[`.mat-mdc-progress-spinner {
  --mat-progress-spinner-animation-multiplier: 1;
  display: block;
  overflow: hidden;
  line-height: 0;
  position: relative;
  direction: ltr;
  transition: opacity 250ms cubic-bezier(0.4, 0, 0.6, 1);
}
.mat-mdc-progress-spinner circle {
  stroke-width: var(--mat-progress-spinner-active-indicator-width, 4px);
}
.mat-mdc-progress-spinner._mat-animation-noopable, .mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__determinate-circle {
  transition: none !important;
}
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__indeterminate-circle-graphic,
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__spinner-layer,
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__indeterminate-container {
  animation: none !important;
}
.mat-mdc-progress-spinner._mat-animation-noopable .mdc-circular-progress__indeterminate-container circle {
  stroke-dasharray: 0 !important;
}
@media (forced-colors: active) {
  .mat-mdc-progress-spinner .mdc-circular-progress__indeterminate-circle-graphic,
  .mat-mdc-progress-spinner .mdc-circular-progress__determinate-circle {
    stroke: currentColor;
    stroke: CanvasText;
  }
}

.mat-progress-spinner-reduced-motion {
  --mat-progress-spinner-animation-multiplier: 1.25;
}

.mdc-circular-progress__determinate-container,
.mdc-circular-progress__indeterminate-circle-graphic,
.mdc-circular-progress__indeterminate-container,
.mdc-circular-progress__spinner-layer {
  position: absolute;
  width: 100%;
  height: 100%;
}

.mdc-circular-progress__determinate-container {
  transform: rotate(-90deg);
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__determinate-container {
  opacity: 0;
}

.mdc-circular-progress__indeterminate-container {
  font-size: 0;
  letter-spacing: 0;
  white-space: nowrap;
  opacity: 0;
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__indeterminate-container {
  opacity: 1;
  animation: mdc-circular-progress-container-rotate calc(1568.2352941176ms * var(--mat-progress-spinner-animation-multiplier)) linear infinite;
}

.mdc-circular-progress__determinate-circle-graphic,
.mdc-circular-progress__indeterminate-circle-graphic {
  fill: transparent;
}

.mat-mdc-progress-spinner .mdc-circular-progress__determinate-circle,
.mat-mdc-progress-spinner .mdc-circular-progress__indeterminate-circle-graphic {
  stroke: var(--mat-progress-spinner-active-indicator-color, var(--mat-sys-primary));
}
@media (forced-colors: active) {
  .mat-mdc-progress-spinner .mdc-circular-progress__determinate-circle,
  .mat-mdc-progress-spinner .mdc-circular-progress__indeterminate-circle-graphic {
    stroke: CanvasText;
  }
}

.mdc-circular-progress__determinate-circle {
  transition: stroke-dashoffset 500ms cubic-bezier(0, 0, 0.2, 1);
}

.mdc-circular-progress__gap-patch {
  position: absolute;
  top: 0;
  left: 47.5%;
  box-sizing: border-box;
  width: 5%;
  height: 100%;
  overflow: hidden;
}

.mdc-circular-progress__gap-patch .mdc-circular-progress__indeterminate-circle-graphic {
  left: -900%;
  width: 2000%;
  transform: rotate(180deg);
}
.mdc-circular-progress__circle-clipper .mdc-circular-progress__indeterminate-circle-graphic {
  width: 200%;
}
.mdc-circular-progress__circle-right .mdc-circular-progress__indeterminate-circle-graphic {
  left: -100%;
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__circle-left .mdc-circular-progress__indeterminate-circle-graphic {
  animation: mdc-circular-progress-left-spin calc(1333ms * var(--mat-progress-spinner-animation-multiplier)) cubic-bezier(0.4, 0, 0.2, 1) infinite both;
}
.mdc-circular-progress--indeterminate .mdc-circular-progress__circle-right .mdc-circular-progress__indeterminate-circle-graphic {
  animation: mdc-circular-progress-right-spin calc(1333ms * var(--mat-progress-spinner-animation-multiplier)) cubic-bezier(0.4, 0, 0.2, 1) infinite both;
}

.mdc-circular-progress__circle-clipper {
  display: inline-flex;
  position: relative;
  width: 50%;
  height: 100%;
  overflow: hidden;
}

.mdc-circular-progress--indeterminate .mdc-circular-progress__spinner-layer {
  animation: mdc-circular-progress-spinner-layer-rotate calc(5332ms * var(--mat-progress-spinner-animation-multiplier)) cubic-bezier(0.4, 0, 0.2, 1) infinite both;
}

@keyframes mdc-circular-progress-container-rotate {
  to {
    transform: rotate(360deg);
  }
}
@keyframes mdc-circular-progress-spinner-layer-rotate {
  12.5% {
    transform: rotate(135deg);
  }
  25% {
    transform: rotate(270deg);
  }
  37.5% {
    transform: rotate(405deg);
  }
  50% {
    transform: rotate(540deg);
  }
  62.5% {
    transform: rotate(675deg);
  }
  75% {
    transform: rotate(810deg);
  }
  87.5% {
    transform: rotate(945deg);
  }
  100% {
    transform: rotate(1080deg);
  }
}
@keyframes mdc-circular-progress-left-spin {
  from {
    transform: rotate(265deg);
  }
  50% {
    transform: rotate(130deg);
  }
  to {
    transform: rotate(265deg);
  }
}
@keyframes mdc-circular-progress-right-spin {
  from {
    transform: rotate(-265deg);
  }
  50% {
    transform: rotate(-130deg);
  }
  to {
    transform: rotate(-265deg);
  }
}
`],encapsulation:2,changeDetection:0})}return r})();var U=(()=>{class r{static \u0275fac=function(n){return new(n||r)};static \u0275mod=P({type:r});static \u0275inj=S({imports:[L]})}return r})();function ne(r,l){r&1&&(i(0,"div",0),p(1,"mat-spinner",3),i(2,"p",4),s(3,"Cargando resultados\u2026"),a()())}function ie(r,l){if(r&1){let e=D();i(0,"div",1)(1,"h2",5),s(2,"No pudimos cargar los datos"),a(),i(3,"p",4),s(4),a(),i(5,"button",6),O("click",function(){k(e);let t=d();return w(t.retry.emit())}),s(6,"Reintentar"),a()()}if(r&2){let e=d();o(4),x(e.error())}}function ae(r,l){if(r&1&&(i(0,"div",2)(1,"span",7),s(2,"\u2014"),a(),i(3,"h2",5),s(4,"Sin resultados"),a(),i(5,"p",4),s(6),a()()),r&2){let e=d();o(6),x(e.emptyMessage())}}var Z=class r{loading=h(!1);error=h(null);emptyMessage=h("Todav\xEDa no hay resultados.");retry=V();static \u0275fac=function(e){return new(e||r)};static \u0275cmp=u({type:r,selectors:[["app-query-status"]],inputs:{loading:[1,"loading"],error:[1,"error"],emptyMessage:[1,"emptyMessage"]},outputs:{retry:"retry"},decls:3,vars:1,consts:[["role","status","aria-live","polite",1,"query-status"],["role","alert",1,"query-status","query-status--error"],["role","status",1,"query-status"],["diameter","32","aria-label","Cargando resultados"],[1,"query-status__message"],[1,"query-status__title"],["mat-stroked-button","","type","button",3,"click"],["aria-hidden","true",1,"query-status__symbol"]],template:function(e,n){e&1&&W(0,ne,4,0,"div",0)(1,ie,7,1,"div",1)(2,ae,7,1,"div",2),e&2&&q(n.loading()?0:n.error()?1:2)},dependencies:[H,G,U,K],styles:[".query-status[_ngcontent-%COMP%]{display:grid;justify-items:center;gap:12px;padding:60px 24px;text-align:center;border:1px dashed var(--app-border);border-radius:16px;background:var(--app-surface)}.query-status--error[_ngcontent-%COMP%]{border-color:#cba59f}.query-status__symbol[_ngcontent-%COMP%]{color:var(--app-muted);font-size:32px}.query-status__title[_ngcontent-%COMP%]{margin:0;font-size:20px}.query-status__message[_ngcontent-%COMP%]{max-width:520px;margin:0;color:var(--app-muted);line-height:1.6}"]})};export{Z as a};
