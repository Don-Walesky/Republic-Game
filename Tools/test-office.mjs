// Run after a Release build. Only temporary, isolated worlds and loopback HTTP.
import { spawn, execFileSync } from "node:child_process";
import { mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, resolve } from "node:path";
import { once } from "node:events";
import { setTimeout as delay } from "node:timers/promises";
import assert from "node:assert/strict";
import { createServer } from "node:net";

const seed = Number(process.argv[2] ?? 20261221);
let random = seed;
const next = () => (random = (Math.imul(random, 1664525) + 1013904223) >>> 0);
const dotnet = process.env.REPUBLIC_DOTNET ?? "dotnet";
const dll = resolve("src/Republic.Server/bin/Release/net8.0/Republic.Server.dll");
const dir = mkdtempSync(join(tmpdir(), "republic-test-"));
const probe = createServer().listen(0, "127.0.0.1");
await once(probe, "listening");
const origin = "http://127.0.0.1:" + probe.address().port;
probe.close();
const env = { ...process.env, REPUBLIC_DATA: dir, ASPNETCORE_ENVIRONMENT: "Development",
    REPUBLIC_ORIGIN: origin, ASPNETCORE_URLS: origin, Logging__LogLevel__Default: "Critical" };
let server;
async function start() {
    server = spawn(dotnet, [dll], {env, stdio:"inherit"});
    for (let i=0; i<150; i++) {
        if (server.exitCode !== null) throw Error("Host exited");
        try { if ((await fetch(origin+"/health")).ok) return; } catch {}
        await delay(100);
    }
    throw Error("Host unavailable");
}
async function stop() {
    if (server && server.exitCode === null && !server.signalCode) {
        const closed = once(server,"exit");
        server.kill("SIGKILL");
        await closed;
    }
}
const clients = Array.from({length:5}, (_,i)=>({
    loginName:"tester"+i, name:"Republic of Test "+i,
    auction: (next() & 1) === 1
}));
async function call(route, c, data, status=200, site=origin) {
    const res = await fetch(origin+"/api/"+route, {method:data?"POST":"GET",
        headers:{"content-type":"application/json",cookie:c.cookie??"",origin:site},
        body:data ? JSON.stringify(data) : undefined});
    assert.equal(res.status,status,route+" returned "+res.status);
    if (route === "login" && status===200) {
        const cookie = res.headers.get("set-cookie");
        assert.match(cookie,/httponly/i);
        assert.match(cookie,/samesite=strict/i);
        c.cookie = cookie.split(";")[0];
    }
    return status===200 && route!=="logout" ? res.json() : res.text();
}
const login = c => call("login",c,{loginName:c.loginName,secret:c.secret});
try {
    for (const c of clients)
        c.secret = execFileSync(dotnet,[dll,"invite",c.loginName,c.name],{env,encoding:"utf8"}).trim();
    await start();
    await call("office",{},null,401);
    await call("login",{},{loginName:"tester0",secret:"wrong"},401);
    await Promise.all(clients.map(login));
    const first = clients[0];
    await call("decision",first,{},403,"https://untrusted.invalid");
    await call("decision",first,{countryId:"another",storyId:"x",choiceId:"x",requestId:"a"},400);
    const ws = new WebSocket(origin.replace("http","ws")+"/api/clock", {headers:{Origin:origin,Cookie:first.cookie}});
    const clock = await Promise.race([once(ws,"message"),delay(5000, null, {ref:false})]);
    assert.ok(clock && Number.isFinite(Number(clock[0].data)));
    ws.close();
    const initial = await call("office", first);
    if (initial.tick < 25) await delay((26-initial.tick)*1000);
    const started = performance.now();
    await Promise.all(clients.map(async c=>{
        const state = await call("office",c);
        assert.equal(state.name,c.name);
        assert.equal(state.balance,100_000_000);
        const cmd = {storyId:"story-oil-discovery",choiceId:c.auction?"auction":"nationalize",requestId:"shared"};
        const [a,b] = await Promise.all([call("decision",c,cmd),call("decision",c,cmd)]);
        assert.deepEqual(a,b);
        await call("decision",c,{...cmd,requestId:"new"},409);
        await call("decision",c,{...cmd,choiceId:"missing"},409);
    }));
    const elapsed = performance.now()-started;
    await delay(1600);
    const affected = clients.find(c=>c.auction);
    const state = await call("office",affected);
    const crisis = state.decisions.find(d=>d.category==="Crisis");
    assert.ok(crisis);
    const aid = {storyId:crisis.id,choiceId:"relief",requestId:"aid"};
    await call("decision",clients.find(c=>c!==affected),aid,409);
    await call("decision",affected,aid);
    await stop();
    await start();
    await call("office",first,null,401);
    await Promise.all(clients.map(async c=>{
        await login(c);
        const restored = await call("office",c);
        assert.equal(restored.name,c.name);
        assert.equal(restored.balance,(c.auction?195_000_000:130_000_000)-(c===affected?30_000_000:0));
        assert.equal(restored.approvalRating,(c.auction?33:48)+(c===affected?10:0));
        assert.equal(restored.recent.length,c===affected?2:1);
        assert.equal(restored.decisions.some(d=>d.id==="story-assembly-debate"),!c.auction);
        await call("logout",c,{});
        await call("office",c,null,401);
    }));
    const [seller,buyer,rival] = clients;
    await call("active",seller,{},401);
    await Promise.all([seller,buyer,rival].map(login));
    const active = await call("active",seller,{});
    assert.equal(active.standings.length, clients.length);
    assert.ok(active.standings.every(n => !("balance" in n) && !("approvalRating" in n)));
    const order = async (client,verb) => {
        const state = await call("office",client);
        const action = state.actions.find(a=>a.verb===verb);
        assert.ok(action,verb);
        return {storyId:"office",choiceId:action.id,requestId:verb};
    };
    for (const verb of ["produce","list"])
        await call("decision",seller,await order(seller,verb));
    const [buy,late] = await Promise.all([order(buyer,"buy"),order(rival,"buy")]);
    const sale = await call("decision",buyer,buy);
    assert.equal(sale.cash,-5_000_000);
    await call("decision",rival,late,409);
    await stop();
    await start();
    await Promise.all([seller,buyer].map(login));
    assert.deepEqual(await call("decision",buyer,buy), sale);
    assert.equal((await call("office",buyer)).supplies,100);
    const sold = await call("office",seller);
    assert.equal(sold.balance,active.balance+3_000_000);
    assert.equal(sold.listed,false);
    await login(rival);
    for (const verb of ["produce","list"])
        await call("decision",rival,await order(rival,verb));
    await call("decision",seller,await order(seller,"bid-3"));
    await call("decision",rival,await order(rival,"counter"));
    const contract = await order(seller,"purchase-accept");
    const firstShipment = await call("decision",seller,contract);
    assert.equal(firstShipment.cash,-1_000_000);
    assert.equal((await call("office",rival)).supplies,75);
    assert.equal((await call("office",seller)).supplies,25);
    assert.deepEqual((await call("office",buyer)).orders,[]);
    await call("decision",seller,await order(seller,"purchase-cancel"));
    assert.deepEqual((await call("office",rival)).orders,[]);
    const vs = async (actor,verb,peer) => {
        const state = await call("office",actor);
        const move = state.actions.find(a=>a.verb===verb && a.text.includes(peer.name));
        assert.ok(move,verb);
        return call("decision",actor,{storyId:"office",choiceId:move.id,requestId:verb});
    };
    await call("decision",buyer,await order(buyer,"screen"));
    await vs(seller,"recon",buyer);
    assert.match((await call("office",buyer)).recent[0].headline,/detected/);
    await vs(seller,"Sanctioned",buyer);
    await vs(seller,"challenge",buyer);
    assert.ok((await call("office",buyer)).frontier.some(line=>line.includes("Battle")));
    await call("decision",buyer,await order(buyer,"mediate"));
    await call("decision",seller,await order(seller,"stand-down"));
    assert.ok((await call("office",buyer)).frontier.some(line=>line.includes("ceasefire")));
    for (const verb of ["home-appoint","home-build","home-meet","home-safeguard"])
        await call("decision",buyer,await order(buyer,verb));
    assert.ok((await call("office",buyer)).domestic.some(line=>line.text.includes("active minutes")));
    const register = (await call("office",buyer)).infrastructureReport;
    assert.ok(register.groups.some(g => g.title === "District investment"));
    const abandon = await order(buyer, "home-manage");
    assert.match(abandon.choiceId, /abandon/);
    await call("decision",buyer,abandon);
    const closed = await call("office",buyer);
    assert.ok(closed.domestic.some(line=>line.text.includes("Abandoned")));
    assert.ok(!closed.domestic.some(line=>line.text.includes("active minutes")));
    assert.equal(closed.infrastructureReport.vote, -1);
    const clear = closed.actions.find(a=>a.target?.startsWith("clear/"));
    await call("decision",buyer,{storyId:"office",choiceId:clear.id,requestId:"clear"});
    assert.equal((await call("office",buyer)).infrastructureReport.vote, 0);
    const fiscal = (await call("office", buyer)).economy;
    assert.ok(fiscal.next.purchases >= 5000000);
    assert.ok(fiscal.next.gross > 0);
    const vote = closed.actions.find(a=>a.target?.startsWith("economy/mpr/0/"));
    const latest = await call("office", buyer);
    const current = latest.actions.find(a=>a.target === vote.target);
    await call("decision",buyer,{storyId:"office",choiceId:current.id,requestId:"mpr"});
    assert.ok(!(await call("office",buyer)).actions.some(a=>a.target?.startsWith("economy/mpr/")));
    const works = (await call("office",buyer)).actions.find(a=>a.verb==="home-pair" && a.target==="Roads");
    const beforePair = (await call("office",buyer)).balance;
    await call("decision",buyer,{storyId:"office",choiceId:works.id,requestId:"parallel"});
    const afterPair = await call("office",buyer);
    assert.equal(afterPair.balance, beforePair - 1000000);
    assert.equal(afterPair.domestic.filter(d=>d.text.includes("active minutes")).length,2);
    const director = afterPair.actions.find(a=>a.target?.startsWith("market/director/audit/"));
    assert.ok(director);
    await call("decision",buyer,{storyId:"office",choiceId:director.id,requestId:"director"});
    assert.ok((await call("office",buyer)).economy.market.groups[0].lines[0].includes("Amina"));
    const wage = (await call("office",buyer)).actions.find(a=>a.target==="labour/wage/1250/0");
    assert.ok(wage);
    await call("decision",buyer,{storyId:"office",choiceId:wage.id,requestId:"wage"});
    const labour = (await call("office",buyer)).economy.labour;
    assert.ok(labour.groups[0].lines[0].includes("1,250"));
    assert.ok(!labour.options.some(o=>o.key.startsWith("labour/wage/")));
    const exchange = await call("office",buyer);
    const grain = exchange.actions.find(a=>a.target?.startsWith("commodity/buy/Grain/"));
    assert.ok(grain);
    await call("decision",buyer,{storyId:"office",choiceId:grain.id,requestId:"grain"});
    const filled = await call("office",buyer);
    assert.ok(filled.balance < exchange.balance);
    assert.ok(!filled.economy.commodities.options.some(o=>/^commodity\/(buy|sell)\/Grain\//.test(o.key)));
    const store = filled.actions.find(a=>a.target?.startsWith("commodity/store/Grain/"));
    assert.ok(store);
    await call("decision",buyer,{storyId:"office",choiceId:store.id,requestId:"reserve"});
    const secured = await call("office",buyer);
    assert.equal(secured.balance, filled.balance);
    assert.ok(secured.actions.some(a=>a.target?.startsWith("commodity/release/Grain/")));
    const bond = secured.actions.find(a=>a.target?.startsWith("debt/issue/False/"));
    assert.ok(bond);
    await call("decision",buyer,{storyId:"office",choiceId:bond.id,requestId:"bond"});
    const financed = await call("office",buyer);
    assert.equal(financed.balance, secured.balance + 50000000);
    assert.ok(financed.economy.debt.rating);
    assert.ok(!financed.actions.some(a=>a.target?.startsWith("debt/issue/")));
    const invite = financed.actions.find(a=>a.target?.startsWith("market/invite/Verdant Mills/"));
    assert.ok(invite);
    await call("decision",buyer,{storyId:"office",choiceId:invite.id,requestId:"factory"});
    const bid = await call("office",buyer);
    assert.ok(bid.actions.some(a=>a.target?.startsWith("market/promote/Verdant Mills/")));
    assert.equal(bid.balance, financed.balance);
    const fund = bid.actions.find(a=>a.target?.endsWith("/fund") && a.verb==="home-exchange");
    assert.ok(fund);
    await call("decision",buyer,{storyId:"office",choiceId:fund.id,requestId:"fund"});
    const funded = await call("office",buyer);
    assert.equal(funded.balance, bid.balance - 5000000);
    const share = funded.actions.find(a=>a.target?.includes("/buy/peer-"));
    assert.ok(share);
    await call("decision",buyer,{storyId:"office",choiceId:share.id,requestId:"equity"});
    const portfolio = await call("office",buyer);
    assert.equal(portfolio.balance, funded.balance);
    assert.ok(portfolio.actions.some(a=>a.target?.includes("/sell/peer-")));
    const insurance = portfolio.actions.find(a=>a.verb==="home-bank" && a.target.endsWith("/insurance"));
    assert.ok(insurance);
    await call("decision",buyer,{storyId:"office",choiceId:insurance.id,requestId:"insurance"});
    const covered = await call("office",buyer);
    assert.ok(covered.economy.banking.options.some(o=>o.text.startsWith("End deposit insurance")));
    assert.equal(covered.balance, portfolio.balance);
    const land = covered.actions.find(a=>a.verb==="home-property" && a.target.endsWith("/mixed"));
    assert.ok(land);
    await call("decision",buyer,{storyId:"office",choiceId:land.id,requestId:"land"});
    const zoned = await call("office",buyer);
    assert.equal(zoned.balance, covered.balance - 250000);
    assert.ok(!zoned.actions.some(a=>a.verb==="home-property" && a.target.endsWith("/homes")));
    const levy = zoned.actions.find(a=>a.verb==="home-property" && a.target.endsWith("/tax/50"));
    assert.ok(levy);
    await call("decision",buyer,{storyId:"office",choiceId:levy.id,requestId:"levy"});
    const taxed = await call("office",buyer);
    assert.ok(taxed.economy.next.propertyTax > 0);
    assert.equal(taxed.balance, zoned.balance);
    const vaccines = taxed.actions.find(a=>a.verb==="home-care" && a.target.endsWith("/vaccines"));
    assert.ok(vaccines);
    await call("decision",buyer,{storyId:"office",choiceId:vaccines.id,requestId:"vaccines"});
    const preventive = await call("office",buyer);
    assert.equal(preventive.balance, taxed.balance);
    assert.ok(preventive.economy.next.spending > taxed.economy.next.spending);
    assert.ok(preventive.economy.healthcare.options.some(o=>o.text.startsWith("Stop vaccination")));
    const grants = preventive.actions.find(a=>a.verb==="home-schools" && a.target.endsWith("/research"));
    assert.ok(grants);
    await call("decision",buyer,{storyId:"office",choiceId:grants.id,requestId:"grants"});
    const fundedResearch = await call("office",buyer);
    assert.equal(fundedResearch.balance, preventive.balance);
    assert.ok(fundedResearch.economy.next.spending > preventive.economy.next.spending);
    assert.ok(fundedResearch.economy.education.options.some(o=>o.text.startsWith("Stop university research")));
    const outreach = fundedResearch.actions.find(a=>a.verb==="home-safety" && a.target.endsWith("/community"));
    assert.ok(outreach);
    await call("decision",buyer,{storyId:"office",choiceId:outreach.id,requestId:"outreach"});
    const protectedOffice = await call("office",buyer);
    assert.equal(protectedOffice.balance, fundedResearch.balance);
    assert.equal(Math.round(protectedOffice.economy.next.spending - fundedResearch.economy.next.spending),18000);
    assert.ok(protectedOffice.economy.safety.options.some(o=>o.text.startsWith("Stop community policing")));
    const service = protectedOffice.actions.find(a=>a.verb==="home-transport" && a.target.endsWith("/bus"));
    await call("decision",buyer,{storyId:"office",choiceId:service.id,requestId:"transit"});
    const transit = await call("office",buyer);
    assert.equal(Math.round(transit.economy.next.spending - protectedOffice.economy.next.spending),18000);
    assert.equal(transit.economy.next.fares, transit.economy.transport.flow.bus * 2);
    const gridAid = transit.actions.find(a=>a.verb==="home-grid" && a.target.endsWith("/aid"));
    await call("decision",buyer,{storyId:"office",choiceId:gridAid.id,requestId:"grid-aid"});
    const grid = await call("office",buyer);
    assert.ok(grid.economy.grid.options.some(o=>o.text.startsWith("End electricity subsidy")));
    const farmInputs = grid.actions.find(a=>a.verb==="home-farm" && a.target.endsWith("/inputs"));
    await call("decision",buyer,{storyId:"office",choiceId:farmInputs.id,requestId:"farm-inputs"});
    const farmOffice = await call("office",buyer);
    assert.equal(Math.round(farmOffice.economy.next.spending - grid.economy.next.spending),8000);
    assert.ok(farmOffice.economy.farm.options.some(o=>o.text.startsWith("Stop seedling")));
    const ecoWaste = farmOffice.actions.find(a=>a.verb==="home-eco" && a.target.endsWith("/waste"));
    await call("decision",buyer,{storyId:"office",choiceId:ecoWaste.id,requestId:"eco-waste"});
    const ecoOffice = await call("office",buyer);
    assert.equal(Math.round(ecoOffice.economy.next.spending - farmOffice.economy.next.spending),7000);
    assert.ok(ecoOffice.economy.eco.options.some(o=>o.text.startsWith("Stop waste")));
    const childcare = ecoOffice.actions.find(a=>a.verb==="home-people" && a.target.endsWith("/child"));
    await call("decision",buyer,{storyId:"office",choiceId:childcare.id,requestId:"childcare"});
    const populationOffice = await call("office",buyer);
    assert.equal(Math.round(populationOffice.economy.next.spending - ecoOffice.economy.next.spending),12000);
    assert.ok(populationOffice.economy.people.options.some(o=>o.text.startsWith("Stop childcare")));
    const vatOrder = populationOffice.actions.find(a=>a.verb==="home-tax" && a.target.endsWith("/vat/5"));
    await call("decision",buyer,{storyId:"office",choiceId:vatOrder.id,requestId:"tax-vat"});
    const taxOffice = await call("office",buyer);
    assert.ok(taxOffice.economy.next.additionalTaxes.vat > 0);
    assert.equal(taxOffice.balance, populationOffice.balance);
    let fiscalOffice = taxOffice;
    for (const step of ["open","submit","amend","vote"]) {
        const proposal = fiscalOffice.actions.find(a=>a.verb==="home-budget" && a.target.endsWith("/"+step));
        await call("decision",buyer,{storyId:"office",choiceId:proposal.id,requestId:"budget-"+step});
        fiscalOffice = await call("office",buyer);
    }
    assert.equal(fiscalOffice.balance, taxOffice.balance);
    assert.ok(fiscalOffice.economy.budget.options.some(o=>o.text.startsWith("Prepare supplementary")));
    const compareBid = fiscalOffice.actions.find(a=>a.verb==="home-procure" && a.target.endsWith("/select/RoadRepair"));
    await call("decision",buyer,{storyId:"office",choiceId:compareBid.id,requestId:"compare-repair"});
    const biddingOffice = await call("office",buyer);
    const awardBid = biddingOffice.actions.find(a=>a.verb==="home-procure" && a.target.endsWith("/award/0"));
    await call("decision",buyer,{storyId:"office",choiceId:awardBid.id,requestId:"award-repair"});
    const awardedOffice = await call("office",buyer);
    assert.equal(awardedOffice.balance, fiscalOffice.balance - 25000);
    console.log(JSON.stringify({seed,procurement:"passed",budget:"passed",taxation:"passed",population:"passed",environment:"passed",farm:"passed",grid:"passed",transport:"passed",safety:"passed",education:"passed",healthcare:"passed",housing:"passed",banking:"passed",exchange:"passed",investment:"passed",debt:"passed",commodities:"passed",labour:"passed",business:"passed",parallel:"passed",revenue:"passed",abandonment:"passed",domestic:"passed",mediation:"passed",contracts:"passed",players:clients.length,decisionBatchMs:Math.round(elapsed),restart:"passed",trade:"passed"}));
} finally {
    await stop();
    rmSync(dir,{recursive:true,force:true});
}
