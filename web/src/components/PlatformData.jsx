import { useState, useEffect, useRef } from 'react'
import * as echarts from 'echarts'
import {
  ReloadOutlined,
  UserOutlined,
  ShopOutlined,
  BarChartOutlined,
  DollarOutlined,
  FileTextOutlined,
  ClockCircleOutlined,
  CheckCircleOutlined,
  ShoppingCartOutlined,
} from '@ant-design/icons'
import { getCommonInfo, parseCommonInfo } from '../api/commonInfo'
import './PlatformData.css'

const CHART_COLORS = ['#1890ff', '#52c41a', '#722ed1', '#fa8c16', '#eb2f96']

const MOCK_COMMON = {
  userId: '10001',
  userName: 'demo_user',
  companyName: '示例科技有限公司',
  shopCode: 'SHOP001',
  statusDesc: '正常',
  unRechargeOrder: 3,
  orderInfo: {
    orderToBePay: 5,
    orderDeliver: 2,
    orderRefund: 1,
    orderRefundAll: 12,
    takedOrderNum: 128,
  },
  regTime: '2024-01-15',
  consignmentDays: '180',
  roleDescription: '主账号',
  subUserNum: 2,
  subUserInfo: [
    { userId: '10002', userName: '子账号A' },
    { userId: '10003', userName: '子账号B' },
  ],
}

const ORDER_KEYS = [
  { key: 'orderToBePay', name: '待付款' },
  { key: 'orderDeliver', name: '待发货' },
  { key: 'orderRefund', name: '售后中' },
  { key: 'orderRefundAll', name: '售后完成' },
]

const STAT_CARDS = [
  { key: 'unRechargeOrder', label: '待支付货款', field: 'unRechargeOrder', icon: DollarOutlined },
  { key: 'orderToBePay', label: '待付款订单', icon: FileTextOutlined },
  { key: 'orderDeliver', label: '待发货订单', icon: ClockCircleOutlined },
  { key: 'orderRefund', label: '售后中订单', icon: CheckCircleOutlined },
  { key: 'takedOrderNum', label: '累计订单', icon: ShoppingCartOutlined },
]

function animateStatCards() {
  document.querySelectorAll('.platform-data .stat-card-item').forEach((el, i) => {
    const node = /** @type {HTMLElement} */ (el)
    node.style.opacity = '0'
    node.style.transform = 'translateY(20px)'
    requestAnimationFrame(() => {
      setTimeout(() => {
        node.style.transition = 'opacity 0.45s ease, transform 0.45s ease'
        node.style.opacity = '1'
        node.style.transform = 'translateY(0)'
      }, 150 + i * 80)
    })
  })
}

function PlatformData() {
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState(/** @type {string | null} */ (null))
  const [info, setInfo] = useState(/** @type {typeof MOCK_COMMON | null} */ (null))
  const pieRef = useRef(/** @type {HTMLDivElement | null} */ (null))
  const barRef = useRef(/** @type {HTMLDivElement | null} */ (null))

  const load = async () => {
    setLoading(true)
    setError(null)
    try {
      const res = await getCommonInfo()
      const parsed = parseCommonInfo(res)
      if (!parsed) {
        setInfo(MOCK_COMMON)
        setError('接口未返回有效数据，当前为演示数据')
      } else {
        setInfo(/** @type {typeof MOCK_COMMON} */ (parsed))
      }
    } catch (e) {
      setInfo(MOCK_COMMON)
      setError(e instanceof Error ? e.message : '请求失败，当前为演示数据')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    load()
  }, [])

  useEffect(() => {
    if (!loading && info) animateStatCards()
  }, [loading, info])

  const order = info?.orderInfo || {}
  const pieData = ORDER_KEYS.map(({ key, name }, i) => ({
    name,
    value: Number(order[key]) || 0,
    itemStyle: { color: CHART_COLORS[i % CHART_COLORS.length] },
  })).filter((d) => d.value > 0)

  const barCategories = ORDER_KEYS.map((x) => x.name)
  const barValues = ORDER_KEYS.map(({ key }) => Number(order[key]) || 0)

  useEffect(() => {
    if (!info || !pieRef.current) return undefined
    const chart = echarts.init(pieRef.current)
    if (pieData.length === 0) {
      chart.clear()
      chart.setOption({
        title: { text: '暂无数据', left: 'center', top: 'center', textStyle: { color: '#94a3b8', fontSize: 14 } },
      })
    } else {
      chart.setOption({
        tooltip: { trigger: 'item', formatter: '{b}: {c} ({d}%)' },
        legend: { bottom: 0 },
        series: [{
          type: 'pie',
          radius: ['42%', '68%'],
          center: ['50%', '45%'],
          data: pieData,
          label: { formatter: '{b}\n{d}%' },
        }],
      })
    }
    const onResize = () => chart.resize()
    window.addEventListener('resize', onResize)
    return () => {
      window.removeEventListener('resize', onResize)
      chart.dispose()
    }
  }, [info, pieData])

  useEffect(() => {
    if (!info || !barRef.current) return undefined
    const chart = echarts.init(barRef.current)
    chart.setOption({
      tooltip: { trigger: 'axis' },
      grid: { left: 48, right: 16, top: 24, bottom: 32 },
      xAxis: { type: 'category', data: barCategories, axisLabel: { fontSize: 12 } },
      yAxis: { type: 'value', minInterval: 1 },
      series: [{
        type: 'bar',
        data: barValues,
        itemStyle: { color: '#1890ff', borderRadius: [4, 4, 0, 0] },
        barMaxWidth: 48,
      }],
    })
    const onResize = () => chart.resize()
    window.addEventListener('resize', onResize)
    return () => {
      window.removeEventListener('resize', onResize)
      chart.dispose()
    }
  }, [info, barCategories, barValues])

  const getStatValue = (item) => {
    if (item.field === 'unRechargeOrder') return info?.unRechargeOrder ?? '—'
    if (item.key === 'takedOrderNum') return order.takedOrderNum ?? '—'
    return order[item.key] ?? '—'
  }

  if (loading && !info) {
    return (
      <div className="platform-data platform-data--loading">
        <div className="platform-data__spinner" />
        <p>加载平台数据…</p>
      </div>
    )
  }

  return (
    <div className="platform-data">
      <header className="platform-data__header">
        <div>
          <h1 className="platform-data__title">
            <BarChartOutlined className="platform-data__title-icon" />
            平台数据
          </h1>
          <p className="platform-data__subtitle">账户与订单概览（一般用户权限 · GET /getCommonInfo）</p>
        </div>
        <button type="button" className="platform-data__refresh" onClick={load} disabled={loading}>
          <ReloadOutlined className={loading ? 'platform-data__spin' : ''} />
          刷新
        </button>
      </header>

      {error && (
        <div className="platform-data__banner platform-data__banner--warn" role="status">
          {error}
        </div>
      )}

      <section className="platform-data__profile card-panel">
        <h2 className="platform-data__section-title">用户信息</h2>
        <dl className="platform-data__dl">
          <div className="platform-data__dl-row">
            <dt><UserOutlined /> 用户名</dt>
            <dd>{info?.userName ?? '—'}</dd>
          </div>
          <div className="platform-data__dl-row">
            <dt>用户 ID</dt>
            <dd>{info?.userId ?? '—'}</dd>
          </div>
          <div className="platform-data__dl-row">
            <dt><ShopOutlined /> 公司名称</dt>
            <dd>{info?.companyName ?? '—'}</dd>
          </div>
          <div className="platform-data__dl-row">
            <dt>店铺编码</dt>
            <dd>{info?.shopCode ?? '—'}</dd>
          </div>
          <div className="platform-data__dl-row">
            <dt>状态</dt>
            <dd><span className="platform-data__status">{info?.statusDesc ?? '—'}</span></dd>
          </div>
          <div className="platform-data__dl-row">
            <dt>身份</dt>
            <dd>{info?.roleDescription ?? '—'}</dd>
          </div>
          {info?.regTime != null && (
            <div className="platform-data__dl-row">
              <dt>注册时间</dt>
              <dd>{info.regTime}</dd>
            </div>
          )}
          {info?.consignmentDays != null && info.consignmentDays !== '' && (
            <div className="platform-data__dl-row">
              <dt>寄售剩余天数</dt>
              <dd>{info.consignmentDays}</dd>
            </div>
          )}
        </dl>

        {Number(info?.subUserNum) > 0 && Array.isArray(info?.subUserInfo) && info.subUserInfo.length > 0 && (
          <div className="platform-data__subs">
            <h3 className="platform-data__subs-title">子账号（共 {info.subUserNum} 个）</h3>
            <ul className="platform-data__subs-list">
              {info.subUserInfo.map((sub) => (
                <li key={sub.userId || sub.userName}>
                  <span className="platform-data__subs-name">{sub.userName}</span>
                  <span className="platform-data__subs-id">ID: {sub.userId}</span>
                </li>
              ))}
            </ul>
          </div>
        )}
      </section>

      <section className="platform-data__stats">
        {STAT_CARDS.map((item) => {
          const Icon = item.icon
          return (
            <div key={item.key} className="stat-card-item platform-data__stat-card">
              <div className="platform-data__stat-icon"><Icon /></div>
              <div className="platform-data__stat-body">
                <span className="platform-data__stat-label">{item.label}</span>
                <span className="platform-data__stat-value">{getStatValue(item)}</span>
              </div>
            </div>
          )
        })}
      </section>

      <div className="platform-data__charts">
        <section className="platform-data__chart-card card-panel">
          <h2 className="platform-data__section-title">订单分布</h2>
          <div ref={pieRef} className="platform-data__chart" />
        </section>
        <section className="platform-data__chart-card card-panel">
          <h2 className="platform-data__section-title">订单数量对比</h2>
          <div ref={barRef} className="platform-data__chart" />
        </section>
      </div>
    </div>
  )
}

export default PlatformData
